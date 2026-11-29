import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse, LoginRequest, RegisterRequest, User } from './auth.models';

const SESSION_STORAGE_KEY = 'taskmanager.session';

interface StoredSession {
  token:        string;
  expiresAtUtc: string;
  user:         User;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http    = inject(HttpClient);
  private readonly router  = inject(Router);
  private readonly session = signal<StoredSession | null>(this.restoreSession());

  readonly user  = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.token ?? null);

  isAuthenticated(): boolean {
    const session = this.session();
    if (!session) return false;
    if (hasExpired(session)) {
      this.clearSession();
      return false;
    }
    return true;
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${environment.apiUrl}/auth/login`, request)
      .pipe(tap((response) => this.saveSession(response)));
  }

  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${environment.apiUrl}/auth/register`, request)
      .pipe(tap((response) => this.saveSession(response)));
  }

  logout(): void {
    this.clearSession();
    void this.router.navigate(['/login']);
  }

  private saveSession(response: AuthResponse): void {
    const session: StoredSession = {
      token:        response.accessToken,
      expiresAtUtc: response.expiresAtUtc,
      user:         response.user,
    };
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    this.session.set(session);
  }

  private clearSession(): void {
    localStorage.removeItem(SESSION_STORAGE_KEY);
    this.session.set(null);
  }

  private restoreSession(): StoredSession | null {
    try {
      const storedSessionJson = localStorage.getItem(SESSION_STORAGE_KEY);
      return storedSessionJson ? (JSON.parse(storedSessionJson) as StoredSession) : null;
    } catch {
      return null;
    }
  }
}

function hasExpired(session: StoredSession): boolean {
  return new Date(session.expiresAtUtc).getTime() <= Date.now();
}
