import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';

interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAt: string;
  refreshTokenExpiresAt: string;
}

export interface CurrentUser {
  id: string;
  fullName: string;
  email: string;
  roles: string[];
  preferredLanguage: string;
  timeZone: string;
}

/** Reads the JWT `exp` claim; a token that cannot be read counts as expired. */
function isExpired(token: string): boolean {
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const { exp } = JSON.parse(atob(payload.padEnd(payload.length + (4 - payload.length % 4) % 4, '=')));
    return typeof exp === 'number' && exp * 1000 <= Date.now();
  } catch {
    return true;
  }
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly apiUrl = '/api/v1/auth';
  readonly currentUser = signal<CurrentUser | null>(null);
  /** Reactive signed-in flag for templates (the navbar switches between visitor and user views). */
  readonly signedIn = signal(false);

  constructor() {
    this.signedIn.set(this.isAuthenticated);
  }

  /** Signed in = an access token that has not expired. An expired one is cleared (there is no refresh flow yet). */
  get isAuthenticated(): boolean {
    const token = localStorage.getItem('kalamak.accessToken');
    if (!token) return false;
    if (isExpired(token)) {
      this.clearSession();
      return false;
    }
    return true;
  }

  login(email: string, password: string) {
    return this.http.post<AuthResponse>(`${this.apiUrl}/login`, { email, password }).pipe(
      tap(response => this.storeTokens(response))
    );
  }

  getCurrentUser() {
    return this.http.get<CurrentUser>(`${this.apiUrl}/me`).pipe(
      tap(user => this.currentUser.set(user))
    );
  }

  hasRole(role: string): boolean {
    return this.currentUser()?.roles.includes(role) ?? false;
  }

  logout() {
    const refreshToken = localStorage.getItem('kalamak.refreshToken');
    if (refreshToken) {
      this.http.post(`${this.apiUrl}/logout`, { refreshToken }).subscribe();
    }
    this.clearSession();
    void this.router.navigate(['/app/feed']);
  }

  /** Forgets the tokens and user locally, without calling the API. */
  clearSession() {
    localStorage.removeItem('kalamak.accessToken');
    localStorage.removeItem('kalamak.refreshToken');
    this.currentUser.set(null);
    this.signedIn.set(false);
  }

  get accessToken(): string | null {
    return localStorage.getItem('kalamak.accessToken');
  }

  private storeTokens(response: AuthResponse) {
    localStorage.setItem('kalamak.accessToken', response.accessToken);
    localStorage.setItem('kalamak.refreshToken', response.refreshToken);
    this.signedIn.set(true);
  }
}
