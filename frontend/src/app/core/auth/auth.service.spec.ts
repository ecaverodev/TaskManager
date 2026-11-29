import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { AuthResponse } from './auth.models';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  const authResponse = (expiresInMs = 3_600_000): AuthResponse => ({
    accessToken:  'jwt',
    expiresAtUtc: new Date(Date.now() + expiresInMs).toISOString(),
    user:         { id: '1', email: 'demo@taskmanager.dev', fullName: 'Demo User' },
  });

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    service = TestBed.inject(AuthService);
    http    = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('starts signed out', () => {
    expect(service.isAuthenticated()).toBeFalse();
    expect(service.user()).toBeNull();
  });

  it('stores the session after login', () => {
    service.login({ email: 'demo@taskmanager.dev', password: 'Demo123!' }).subscribe();
    const loginRequest = http.expectOne(`${environment.apiUrl}/auth/login`);
    expect(loginRequest.request.method).toBe('POST');
    loginRequest.flush(authResponse());

    expect(service.isAuthenticated()).toBeTrue();
    expect(service.token()).toBe('jwt');
    expect(service.user()?.fullName).toBe('Demo User');
    expect(localStorage.getItem('taskmanager.session')).toContain('jwt');
  });

  it('treats an expired token as signed out and clears it', () => {
    service.register({ email: 'a@b.com', password: 'Passw0rd!', fullName: 'A' }).subscribe();
    http.expectOne(`${environment.apiUrl}/auth/register`).flush(authResponse(-1000));

    expect(service.isAuthenticated()).toBeFalse();
    expect(localStorage.getItem('taskmanager.session')).toBeNull();
  });

  it('clears the session on logout', () => {
    service.login({ email: 'x@y.com', password: 'p' }).subscribe();
    http.expectOne(`${environment.apiUrl}/auth/login`).flush(authResponse());

    service.logout();

    expect(service.isAuthenticated()).toBeFalse();
    expect(service.token()).toBeNull();
  });
});
