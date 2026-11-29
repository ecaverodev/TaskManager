import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { TaskListOptions } from './task.models';
import { TaskOptionsService } from './task-options.service';

describe('TaskOptionsService', () => {
  let service: TaskOptionsService;
  let http: HttpTestingController;
  const optionsUrl = `${environment.apiUrl}/tasks/options`;
  const optionsFromApi: TaskListOptions = {
    pageSizes: [5, 10, 20, 50], defaultPageSize: 10, maxPageSize: 100,
    statuses:  ['Todo', 'InProgress', 'Done'], focuses: ['Open', 'Todo', 'InProgress', 'Done', 'Overdue'],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(TaskOptionsService);
    http    = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('fetches the options from the API once and exposes them', async () => {
    const firstLoad                       = service.load();
    const secondLoadSharingTheSameRequest = service.load();
    http.expectOne(optionsUrl).flush(optionsFromApi);

    expect(await firstLoad).toEqual(optionsFromApi);
    expect(await secondLoadSharingTheSameRequest).toEqual(optionsFromApi);
    expect(service.loadedOptions()).toEqual(optionsFromApi);
  });

  it('can retry after a failure', async () => {
    const failedLoad = service.load();
    http.expectOne(optionsUrl).flush(null, { status: 500, statusText: 'Server Error' });
    await expectAsync(failedLoad).toBeRejected();

    const retriedLoad = service.load();
    http.expectOne(optionsUrl).flush(optionsFromApi);
    expect(await retriedLoad).toEqual(optionsFromApi);
  });
});
