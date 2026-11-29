import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { acceptLanguageInterceptor } from './accept-language.interceptor';
import { LanguageCode, LanguageService } from './language.service';

describe('acceptLanguageInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  const currentLanguage = signal<LanguageCode>('es');
  const tasksUrl = `${environment.apiUrl}/tasks`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([acceptLanguageInterceptor])),
        provideHttpClientTesting(),
        { provide: LanguageService, useValue: { currentLanguage } },
      ],
    });
    http    = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('sends the UI language to our API', async () => {
    const response = firstValueFrom(http.get(tasksUrl));
    const request  = backend.expectOne(tasksUrl);
    expect(request.request.headers.get('Accept-Language')).toBe('es');
    request.flush([]);
    await response;
  });

  it('does not send the language header to other sites', async () => {
    const response = firstValueFrom(http.get('https://example.com/data'));
    const request  = backend.expectOne('https://example.com/data');
    expect(request.request.headers.has('Accept-Language')).toBeFalse();
    request.flush({});
    await response;
  });
});
