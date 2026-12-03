import { Inject, Injectable, inject } from '@angular/core';
import { HttpBackend, HttpClient } from '@angular/common/http';
import { Observable, catchError, finalize, map, of, shareReplay, tap } from 'rxjs';
import { API_BASE_URL } from './api-config';
import { AuthTokenResult, RefreshResponse } from './models';
import { TokenStore } from './token-store';

/**
 * Refreshes the access token with HttpBackend so this request bypasses the
 * auth interceptor (which would otherwise recurse). Concurrent 401s share a
 * single refresh request.
 */
@Injectable({ providedIn: 'root' })
export class AuthRefreshService {
  private readonly http = new HttpClient(inject(HttpBackend));
  private readonly store = inject(TokenStore);
  private inFlight: Observable<AuthTokenResult | null> | null = null;

  constructor(@Inject(API_BASE_URL) private readonly baseUrl: string) {}

  refresh(): Observable<AuthTokenResult | null> {
    if (this.inFlight) {
      return this.inFlight;
    }

    this.inFlight = this.http
      .post<RefreshResponse>(
        `${this.baseUrl}/auth/refresh`,
        {},
        { withCredentials: true },
      )
      .pipe(
        tap((response) =>
          this.store.setSession(
            response.token.accessToken,
            response.token.roles,
            this.store.displayName() || undefined,
          ),
        ),
        map((response) => response.token),
        catchError(() => {
          this.store.clear();
          return of(null);
        }),
        finalize(() => {
          this.inFlight = null;
        }),
        shareReplay({ bufferSize: 1, refCount: false }),
      );

    return this.inFlight;
  }
}
