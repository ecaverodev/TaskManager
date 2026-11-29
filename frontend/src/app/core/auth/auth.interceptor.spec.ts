import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  const token = signal<string | null>('jwt');
  const auth  = { token, logout: jasmine.createSpy('logout') };

  beforeEach(() => {
    token.set('jwt');
    auth.logout.calls.reset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
      ],
    });
    http    = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('adds the bearer token to API calls', () => {
    http.get(`${environment.apiUrl}/tasks`).subscribe();
    const request = backend.expectOne(`${environment.apiUrl}/tasks`);
    expect(request.request.headers.get('Authorization')).toBe('Bearer jwt');
    request.flush([]);
  });

  it('never sends the token to third-party URLs', () => {
    http.get('https://example.com/data').subscribe();
    const request = backend.expectOne('https://example.com/data');
    expect(request.request.headers.has('Authorization')).toBeFalse();
    request.flush({});
  });

  it('does not attach a token when signed out', () => {
    token.set(null);
    http.get(`${environment.apiUrl}/tasks`).subscribe();
    const request = backend.expectOne(`${environment.apiUrl}/tasks`);
    expect(request.request.headers.has('Authorization')).toBeFalse();
    request.flush([]);
  });

  it('logs out when the API returns 401', () => {
    http.get(`${environment.apiUrl}/tasks`).subscribe({ error: () => undefined });
    backend.expectOne(`${environment.apiUrl}/tasks`).flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(auth.logout).toHaveBeenCalled();
  });

  it('does not log out on a failed login (wrong password)', () => {
    http.post(`${environment.apiUrl}/auth/login`, {}).subscribe({ error: () => undefined });
    backend
      .expectOne(`${environment.apiUrl}/auth/login`)
      .flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(auth.logout).not.toHaveBeenCalled();
  });
});
