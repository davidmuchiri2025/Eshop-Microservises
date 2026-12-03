import { Inject, Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import {
  Observable,
  catchError,
  finalize,
  firstValueFrom,
  map,
  of,
  switchMap,
  tap,
} from 'rxjs';
import { API_BASE_URL } from './api-config';
import {
  LoginResponse,
  MeResponse,
  RegisterResponse,
} from './models';
import { AuthRefreshService } from './auth-refresh.service';
import { TokenStore } from './token-store';

export interface LoginCredentials {
  email: string;
  password: string;
}

export interface RegisterDetails {
  email: string;
  password: string;
  displayName?: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly store = inject(TokenStore);
  private readonly refreshService = inject(AuthRefreshService);

  constructor(@Inject(API_BASE_URL) private readonly baseUrl: string) {}

  login(credentials: LoginCredentials): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${this.baseUrl}/auth/login`, credentials, {
        withCredentials: true,
      })
      .pipe(
        tap((response) =>
          this.store.setSession(
            response.token.accessToken,
            response.roles,
            response.displayName,
          ),
        ),
      );
  }

  register(details: RegisterDetails): Observable<RegisterResponse> {
    return this.http
      .post<RegisterResponse>(`${this.baseUrl}/auth/register`, details, {
        withCredentials: true,
      })
      .pipe(
        tap((response) =>
          this.store.setSession(
            response.token.accessToken,
            response.token.roles,
            details.displayName || details.email,
          ),
        ),
      );
  }

  me(): Observable<MeResponse> {
    return this.http.get<MeResponse>(`${this.baseUrl}/auth/me`).pipe(
      tap((profile) => this.store.setProfile(profile.displayName, profile.roles)),
    );
  }

  logout(): Observable<void> {
    return this.http
      .post<void>(`${this.baseUrl}/auth/logout`, {}, { withCredentials: true })
      .pipe(
        catchError(() => of(void 0)),
        finalize(() => this.store.clear()),
        map(() => void 0),
      );
  }

  /**
   * Restores the in-memory access token from the HttpOnly refresh cookie.
   * Safe to call on every full page load; failures simply leave the user
   * signed out.
   */
  restoreSession(): Promise<void> {
    return firstValueFrom(
      this.refreshService.refresh().pipe(
        switchMap((token) =>
          token
            ? this.me().pipe(catchError(() => of(null)))
            : of(null),
        ),
        map(() => void 0),
      ),
    ).catch(() => void 0);
  }
}
