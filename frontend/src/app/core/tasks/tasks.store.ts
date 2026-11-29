import { HttpClient, HttpParams } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { toErrorMessage } from '../api-error';
import { CreateTaskRequest, PagedResult, Task, TaskFocus, TaskStatus, TaskSummary, UpdateTaskRequest } from './task.models';
import { TaskOptionsService } from './task-options.service';

export const ALL_STATUSES_TAB = 'All';
export type StatusTab         = typeof ALL_STATUSES_TAB | TaskStatus;
export type { TaskFocus } from './task.models';

export type TaskCounts = Record<StatusTab, number> & { overdue: number };

@Injectable({ providedIn: 'root' })
export class TasksStore {
  private readonly http        = inject(HttpClient);
  private readonly taskOptions = inject(TaskOptionsService);
  private readonly tasksUrl = `${environment.apiUrl}/tasks`;

  private readonly cachedPages          = new Map<string, PagedResult<Task>>();
  private readonly pageRequestsInFlight = new Map<string, Promise<PagedResult<Task>>>();
  private latestLoadId                  = 0;

  private readonly currentPage    = signal<PagedResult<Task> | null>(null);
  private readonly currentSummary = signal<TaskSummary | null>(null);

  readonly loading         = signal(false);
  readonly error           = signal<string | null>(null);
  readonly statusTab       = signal<StatusTab>(ALL_STATUSES_TAB);
  readonly focus           = signal<TaskFocus | null>(null);
  readonly searchText      = signal('');
  readonly pageNumber      = signal(1);
  readonly pageSize        = signal<number | null>(null);
  readonly pageSizeChoices = computed(() => this.taskOptions.loadedOptions()?.pageSizes ?? []);
  readonly statuses        = computed(() => this.taskOptions.loadedOptions()?.statuses ?? []);

  readonly visibleTasks = computed(() => this.currentPage()?.items ?? []);
  readonly totalCount   = computed(() => this.currentPage()?.totalCount ?? 0);
  readonly hasLoaded    = computed(() => this.currentPage() !== null && this.currentSummary() !== null);

  readonly counts = computed<TaskCounts>(() => {
    const summary = this.currentSummary();
    return {
      All:        summary?.all ?? 0,
      Todo:       summary?.todo ?? 0,
      InProgress: summary?.inProgress ?? 0,
      Done:       summary?.done ?? 0,
      overdue:    summary?.overdue ?? 0,
    };
  });

  reset(): void {
    this.cachedPages.clear();
    this.pageRequestsInFlight.clear();
    this.currentPage.set(null);
    this.currentSummary.set(null);
    this.error.set(null);
    this.statusTab.set(ALL_STATUSES_TAB);
    this.focus.set(null);
    this.searchText.set('');
    this.pageNumber.set(1);
  }

  async load(): Promise<void> {
    const loadId       = ++this.latestLoadId;
    const isSuperseded = () => loadId !== this.latestLoadId;

    if (this.pageSize() === null) {
      try {
        const options = this.taskOptions.loadedOptions() ?? (await this.taskOptions.load());
        this.pageSize.set(options.defaultPageSize);
      } catch (error) {
        this.error.set(toErrorMessage(error));
        return;
      }
    }
    const cachedPage = this.cachedPages.get(this.cacheKey(this.pageNumber()));
    if (cachedPage) this.currentPage.set(cachedPage);

    this.loading.set(!cachedPage);
    this.error.set(null);
    try {
      const [page, summary] = await Promise.all([
        cachedPage ? Promise.resolve(cachedPage) : this.fetchPage(this.pageNumber()),
        firstValueFrom(this.http.get<TaskSummary>(`${this.tasksUrl}/summary`, { params: this.focusAndSearchQueryParams() })),
      ]);
      if (isSuperseded()) return;
      this.currentPage.set(page);
      this.currentSummary.set(summary);

      if (isEmptyBecauseTheLastPageShrank(page)) {
        this.pageNumber.set(page.totalPages);
        await this.load();
        return;
      }
      this.prefetchNextPage(page);
    } catch (error) {
      if (!isSuperseded()) this.error.set(toErrorMessage(error));
    } finally {
      if (!isSuperseded()) this.loading.set(false);
    }
  }

  goToPage(pageNumber: number, pageSize?: number): Promise<void> {
    if (pageSize !== undefined && pageSize !== this.pageSize()) {
      this.pageSize.set(pageSize);
      pageNumber = 1;
    }
    this.pageNumber.set(pageNumber);
    return this.load();
  }

  selectStatusTab(tab: StatusTab): Promise<void> {
    this.statusTab.set(tab);
    this.pageNumber.set(1);
    return this.load();
  }

  toggleFocus(focus: TaskFocus): Promise<void> {
    this.focus.update((currentFocus) => (currentFocus === focus ? null : focus));
    this.statusTab.set(ALL_STATUSES_TAB);
    this.pageNumber.set(1);
    return this.load();
  }

  clearFocus(): Promise<void> {
    this.focus.set(null);
    this.pageNumber.set(1);
    return this.load();
  }

  search(typedText: string): Promise<void> {
    const searchText = typedText.trim();
    if (searchText === this.searchText()) return Promise.resolve();
    this.searchText.set(searchText);
    this.pageNumber.set(1);
    return this.load();
  }

  async create(request: CreateTaskRequest): Promise<Task> {
    const createdTask = await firstValueFrom(this.http.post<Task>(this.tasksUrl, request));
    await this.reloadDiscardingCachedPages();
    return createdTask;
  }

  async update(taskId: string, request: UpdateTaskRequest): Promise<Task> {
    const updatedTask = await firstValueFrom(this.http.put<Task>(`${this.tasksUrl}/${taskId}`, request));
    await this.reloadDiscardingCachedPages();
    return updatedTask;
  }

  async setStatus(task: Task, status: TaskStatus): Promise<void> {
    try {
      await firstValueFrom(this.http.post<Task>(`${this.tasksUrl}/${task.id}/status`, { status }));
      await this.reloadDiscardingCachedPages();
    } catch (error) {
      this.error.set(toErrorMessage(error));
    }
  }

  async remove(taskId: string): Promise<void> {
    try {
      await firstValueFrom(this.http.delete<void>(`${this.tasksUrl}/${taskId}`));
      await this.reloadDiscardingCachedPages();
    } catch (error) {
      this.error.set(toErrorMessage(error));
    }
  }

  private reloadDiscardingCachedPages(): Promise<void> {
    this.cachedPages.clear();
    this.pageRequestsInFlight.clear();
    return this.load();
  }

  private prefetchNextPage(currentPage: PagedResult<Task>): void {
    const nextPageNumber = currentPage.page + 1;
    if (nextPageNumber > currentPage.totalPages || this.cachedPages.has(this.cacheKey(nextPageNumber))) return;
    this.fetchPage(nextPageNumber).catch(() => undefined);
  }

  private fetchPage(pageNumber: number): Promise<PagedResult<Task>> {
    const cacheKey        = this.cacheKey(pageNumber);
    const requestInFlight = this.pageRequestsInFlight.get(cacheKey);
    if (requestInFlight) return requestInFlight;

    let params     = this.focusAndSearchQueryParams().set('page', pageNumber);
    const pageSize = this.pageSize();
    if (pageSize !== null) params = params.set('pageSize', pageSize);
    const statusTab = this.statusTab();
    if (statusTab !== ALL_STATUSES_TAB) params = params.set('status', statusTab);

    const pageRequest = firstValueFrom(this.http.get<PagedResult<Task>>(this.tasksUrl, { params }))
      .then((page) => {
        this.cachedPages.set(cacheKey, page);
        return page;
      })
      .finally(() => this.pageRequestsInFlight.delete(cacheKey));
    this.pageRequestsInFlight.set(cacheKey, pageRequest);
    return pageRequest;
  }

  private focusAndSearchQueryParams(): HttpParams {
    let params  = new HttpParams();
    const focus = this.focus();
    if (focus) params = params.set('focus', focus);
    const searchText = this.searchText();
    if (searchText) params = params.set('search', searchText);
    return params;
  }

  private cacheKey(pageNumber: number): string {
    return JSON.stringify([this.focus(), this.searchText(), this.statusTab(), this.pageSize(), pageNumber]);
  }
}

function isEmptyBecauseTheLastPageShrank(page: PagedResult<Task>): boolean {
  return page.items.length === 0 && page.page > 1 && page.totalCount > 0;
}
