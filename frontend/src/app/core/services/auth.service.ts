import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginResponse, ProfileDto } from '../models/api.models';

const TOKEN_KEY = 'auction_platform_jwt';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  readonly token = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  readonly profile = signal<ProfileDto | null>(null);
  readonly sessionVersion = signal(0);
  readonly isAuthenticated = computed(() => Boolean(this.token()));

  constructor() {
    if (this.token()) {
      this.refreshProfile().subscribe({
        error: (err: unknown) => {
          if (err instanceof HttpErrorResponse && err.status === 401) {
            this.clearSession();
          }
        }
      });
    }
  }

  getToken(): string | null {
    return this.token();
  }

  login(email: string, password: string): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${environment.apiUrl}/auth/login`, { email, password })
      .pipe(
        tap((res) => {
          localStorage.setItem(TOKEN_KEY, res.accessToken);
          this.token.set(res.accessToken);
          this.sessionVersion.update((v) => v + 1);
          this.refreshProfile().subscribe();
        })
      );
  }

  register(payload: {
    email: string;
    password: string;
    fullName: string;
    phone?: string | null;
  }): Observable<{ userId: string; email: string; fullName: string }> {
    return this.http.post<{ userId: string; email: string; fullName: string }>(
      `${environment.apiUrl}/auth/register`,
      payload
    );
  }

  refreshProfile(): Observable<ProfileDto> {
    return this.http
      .get<ProfileDto>(`${environment.apiUrl}/profile`)
      .pipe(tap((p) => this.profile.set(p)));
  }

  logout(): void {
    if (this.token()) {
      this.http.post(`${environment.apiUrl}/auth/logout`, {}).subscribe({ error: () => {} });
    }
    this.clearSession();
    void this.router.navigate(['/']);
  }

  clearSession(): void {
    localStorage.removeItem(TOKEN_KEY);
    this.token.set(null);
    this.profile.set(null);
    this.sessionVersion.update((v) => v + 1);
  }
}
