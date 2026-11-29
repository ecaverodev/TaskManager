import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { PagedResult, Task, TaskListOptions, TaskSummary } from './task.models';
import { TaskOptionsService } from './task-options.service';
import { TasksStore } from './tasks.store';

const tasksUrl = `${environment.apiUrl}/tasks`;

function buildTask(overrides: Partial<Task>): Task {
  return {
    id:                 crypto.randomUUID(),
    title:              'Task',
    description:        null,
    status:             'Todo',
    dueDate:            null,
    isOverdue:          false,
    startDate:          '2026-11-26',
    allowedTransitions: ['InProgress'],
    createdAtUtc:       '2026-11-26T12:00:00Z',
    updatedAtUtc:       '2026-11-26T12:00:00Z',
    ...overrides,
  };
}

function pageOf(items: Task[], page: number, totalCount: number, pageSize = 10): PagedResult<Task> {
  return { items, page, pageSize, totalCount, totalPages: Math.ceil(totalCount / pageSize) };
}

const buildSummary = (counts: Partial<TaskSummary> = {}): TaskSummary => ({
  all: 0, todo: 0, inProgress: 0, done: 0, overdue: 0, ...counts,
});

describe('TasksStore', () => {
  let store: TasksStore;
  let http: HttpTestingController;

  const optionsFromApi: TaskListOptions = {
    pageSizes:       [5, 10, 20, 50],
    defaultPageSize: 10,
    maxPageSize:     100,
    statuses:        ['Todo', 'InProgress', 'Done'],
    focuses:         ['Open', 'Todo', 'InProgress', 'Done', 'Overdue'],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide:  TaskOptionsService,
          useValue: { loadedOptions: signal(optionsFromApi), load: () => Promise.resolve(optionsFromApi) },
        },
      ],
    });
    store = TestBed.inject(TasksStore);
    http  = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  const pageRequest = (pageNumber: number): TestRequest =>
    http.expectOne((request) => request.url === tasksUrl && request.params.get('page') === String(pageNumber));
  const summaryRequest = (): TestRequest => http.expectOne((request) => request.url === `${tasksUrl}/summary`);

  async function loadFirstOfTwentyFiveTasksAndLetPageTwoPrefetchFinish(): Promise<void> {
    const loading = store.load();
    pageRequest(1).flush(pageOf([buildTask({ title: 'p1' })], 1, 25));
    summaryRequest().flush(buildSummary({ all: 25, todo: 20, done: 5 }));
    await loading;
    pageRequest(2).flush(pageOf([buildTask({ title: 'p2' })], 2, 25));
    await Promise.resolve();
  }

  it('takes the page-size choices, the default size and the statuses from the API options', () => {
    expect(store.pageSizeChoices()).toEqual([5, 10, 20, 50]);
    expect(store.statuses()).toEqual(['Todo', 'InProgress', 'Done']);
    expect(store.pageSize()).toBeNull();
  });

  it('loads one page and the summary from the server', async () => {
    const loading          = store.load();
    const firstPageRequest = pageRequest(1);
    expect(firstPageRequest.request.params.get('pageSize')).toBe('10');
    firstPageRequest.flush(pageOf([buildTask({ title: 'a' })], 1, 1));
    summaryRequest().flush(buildSummary({ all: 1, todo: 1, overdue: 1 }));
    await loading;

    expect(store.loading()).toBeFalse();
    expect(store.visibleTasks().map((task) => task.title)).toEqual(['a']);
    expect(store.totalCount()).toBe(1);
    expect(store.counts()).toEqual({ All: 1, Todo: 1, InProgress: 0, Done: 0, overdue: 1 });
  });

  it('prefetches the next page and serves it from the cache without a new page request', async () => {
    await loadFirstOfTwentyFiveTasksAndLetPageTwoPrefetchFinish();

    const paging = store.goToPage(2);
    expect(store.visibleTasks().map((task) => task.title)).toEqual(['p2']);
    expect(store.loading()).toBeFalse();
    summaryRequest().flush(buildSummary({ all: 25 }));
    await paging;

    pageRequest(3).flush(pageOf([], 3, 25));
  });

  it('does not prefetch past the last page', async () => {
    const loading = store.load();
    pageRequest(1).flush(pageOf([buildTask({})], 1, 3));
    summaryRequest().flush(buildSummary({ all: 3 }));
    await loading;

    http.expectNone((request) => request.params.get('page') === '2');
    expect(store.totalCount()).toBe(3);
  });

  it('sends the card focus to both endpoints and goes back to page 1', async () => {
    await loadFirstOfTwentyFiveTasksAndLetPageTwoPrefetchFinish();

    const focusing         = store.toggleFocus('Overdue');
    const firstPageRequest = pageRequest(1);
    expect(firstPageRequest.request.params.get('focus')).toBe('Overdue');
    firstPageRequest.flush(pageOf([buildTask({ isOverdue: true })], 1, 1));
    const focusedSummaryRequest = summaryRequest();
    expect(focusedSummaryRequest.request.params.get('focus')).toBe('Overdue');
    focusedSummaryRequest.flush(buildSummary({ all: 1, todo: 1, overdue: 1 }));
    await focusing;

    expect(store.pageNumber()).toBe(1);
  });

  it('clicking the focused card again clears the focus', async () => {
    await loadFirstOfTwentyFiveTasksAndLetPageTwoPrefetchFinish();

    const focusing = store.toggleFocus('Done');
    pageRequest(1).flush(pageOf([], 1, 0));
    summaryRequest().flush(buildSummary());
    await focusing;

    const unfocusing = store.toggleFocus('Done');
    expect(store.focus()).toBeNull();
    summaryRequest().flush(buildSummary({ all: 25 }));
    await unfocusing;
  });

  it('sends the status tab as a filter', async () => {
    const selecting        = store.selectStatusTab('Done');
    const firstPageRequest = pageRequest(1);
    expect(firstPageRequest.request.params.get('status')).toBe('Done');
    firstPageRequest.flush(pageOf([buildTask({ status: 'Done' })], 1, 1));
    summaryRequest().flush(buildSummary({ all: 1, done: 1 }));
    await selecting;
  });

  it('sends the search text, trimmed, to both endpoints and goes back to page 1', async () => {
    await loadFirstOfTwentyFiveTasksAndLetPageTwoPrefetchFinish();
    store.pageNumber.set(2);

    const searching        = store.search('  milk ');
    const firstPageRequest = pageRequest(1);
    expect(firstPageRequest.request.params.get('search')).toBe('milk');
    firstPageRequest.flush(pageOf([buildTask({ title: 'Buy milk' })], 1, 1));
    const searchedSummaryRequest = summaryRequest();
    expect(searchedSummaryRequest.request.params.get('search')).toBe('milk');
    searchedSummaryRequest.flush(buildSummary({ all: 1, todo: 1 }));
    await searching;

    expect(store.pageNumber()).toBe(1);
    expect(store.visibleTasks().map((task) => task.title)).toEqual(['Buy milk']);
    expect(store.counts().All).toBe(1);
  });

  it('keeps the search text when a card focus is added, and sends both', async () => {
    const searching = store.search('report');
    pageRequest(1).flush(pageOf([], 1, 0));
    summaryRequest().flush(buildSummary());
    await searching;

    const focusing         = store.toggleFocus('Overdue');
    const firstPageRequest = pageRequest(1);
    expect(firstPageRequest.request.params.get('search')).toBe('report');
    expect(firstPageRequest.request.params.get('focus')).toBe('Overdue');
    firstPageRequest.flush(pageOf([], 1, 0));
    summaryRequest().flush(buildSummary());
    await focusing;
  });

  it('does not ask the server again when the search text has not changed', async () => {
    await store.search('   ');

    http.expectNone(() => true);
    expect(store.searchText()).toBe('');
  });

  it('sends no search parameter once the search text is cleared', async () => {
    const searching = store.search('milk');
    pageRequest(1).flush(pageOf([], 1, 0));
    summaryRequest().flush(buildSummary());
    await searching;

    const clearing         = store.search('');
    const firstPageRequest = pageRequest(1);
    expect(firstPageRequest.request.params.has('search')).toBeFalse();
    firstPageRequest.flush(pageOf([buildTask({})], 1, 1));
    summaryRequest().flush(buildSummary({ all: 1, todo: 1 }));
    await clearing;
  });

  it('exposes a readable error when loading fails', async () => {
    const loading = store.load();
    pageRequest(1).flush({ title: 'Unexpected error' }, { status: 500, statusText: 'Server Error' });
    summaryRequest().flush(buildSummary());
    await loading;

    expect(store.error()).toBe('Unexpected error');
  });

  it('after creating a task, drops cached pages and reloads the current page', async () => {
    await loadFirstOfTwentyFiveTasksAndLetPageTwoPrefetchFinish();

    const creating      = store.create({ title: 'new', description: null, dueDate: null });
    const createRequest = http.expectOne((request) => request.method === 'POST' && request.url === tasksUrl);
    createRequest.flush(buildTask({ title: 'new' }));
    await Promise.resolve();
    pageRequest(1).flush(pageOf([buildTask({ title: 'new' })], 1, 26));
    summaryRequest().flush(buildSummary({ all: 26 }));
    await creating;
    pageRequest(2).flush(pageOf([], 2, 26));

    expect(store.visibleTasks()[0].title).toBe('new');
    expect(store.counts().All).toBe(26);
  });

  it('moves a task through the workflow endpoint and reloads', async () => {
    const todoTask = buildTask({ title: 'x' });
    const loading  = store.load();
    pageRequest(1).flush(pageOf([todoTask], 1, 1));
    summaryRequest().flush(buildSummary({ all: 1, todo: 1 }));
    await loading;

    const moving = store.setStatus(todoTask, 'InProgress');
    const statusRequest = http.expectOne(`${tasksUrl}/${todoTask.id}/status`);
    expect(statusRequest.request.method).toBe('POST');
    expect(statusRequest.request.body).toEqual({ status: 'InProgress' });
    const startedTask: Task = { ...todoTask, status: 'InProgress', allowedTransitions: ['Done'] };
    statusRequest.flush(startedTask);
    await Promise.resolve();
    pageRequest(1).flush(pageOf([startedTask], 1, 1));
    summaryRequest().flush(buildSummary({ all: 1, inProgress: 1 }));
    await moving;

    expect(store.visibleTasks()[0].allowedTransitions).toEqual(['Done']);
  });

  it('shows the API\'s reason when a workflow step is refused', async () => {
    const todoTask = buildTask({});
    const moving   = store.setStatus(todoTask, 'Done');
    http.expectOne(`${tasksUrl}/${todoTask.id}/status`).flush(
      { errors: { request: ["A task can't move from Todo to Done."] } }, { status: 400, statusText: 'Bad Request' });
    await moving;

    expect(store.error()).toBe("A task can't move from Todo to Done.");
  });

  it('sends the API focus name as-is, with no translation table', async () => {
    const focusing         = store.toggleFocus('InProgress');
    const firstPageRequest = pageRequest(1);
    expect(firstPageRequest.request.params.get('focus')).toBe('InProgress');
    firstPageRequest.flush(pageOf([], 1, 0));
    summaryRequest().flush(buildSummary());
    await focusing;
  });

  it('steps back a page when a delete empties the last page', async () => {
    const onlyTaskOnLastPage = buildTask({});
    store.pageNumber.set(3);
    const loading = store.load();
    pageRequest(3).flush(pageOf([onlyTaskOnLastPage], 3, 21));
    summaryRequest().flush(buildSummary({ all: 21 }));
    await loading;

    const removing = store.remove(onlyTaskOnLastPage.id);
    http.expectOne((request) => request.method === 'DELETE').flush(null, { status: 204, statusText: 'No Content' });
    await Promise.resolve();
    pageRequest(3).flush(pageOf([], 3, 20));
    summaryRequest().flush(buildSummary({ all: 20 }));
    await new Promise((resolve) => setTimeout(resolve));
    pageRequest(2).flush(pageOf([buildTask({ title: 'last' })], 2, 20));
    summaryRequest().flush(buildSummary({ all: 20 }));
    await removing;

    expect(store.pageNumber()).toBe(2);
    expect(store.visibleTasks()[0].title).toBe('last');
  });
});
