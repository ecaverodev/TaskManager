import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { authGuard, guestGuard } from './auth.guards';
import { AuthService } from './auth.service';

describe('auth guards', () => {
  let isSignedIn = false;

  const runGuard = (guard: typeof authGuard) =>
    TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    );

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: { isAuthenticated: () => isSignedIn } }],
    });
  });

  it('authGuard lets signed-in users through', () => {
    isSignedIn = true;
    expect(runGuard(authGuard)).toBeTrue();
  });

  it('authGuard redirects anonymous users to /login', () => {
    isSignedIn     = false;
    const redirect = runGuard(authGuard) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(redirect)).toBe('/login');
  });

  it('guestGuard redirects signed-in users to /tasks', () => {
    isSignedIn     = true;
    const redirect = runGuard(guestGuard) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(redirect)).toBe('/tasks');
  });
});
