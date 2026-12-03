import { inject } from '@angular/core';
import {
  HttpErrorResponse,
  HttpInterceptorFn,
} from '@angular/common/http';
import { catchError, switchMap, throwError } from 'rxjs';
import { API_BASE_URL } from './api-config';
import { AuthRefreshService } from './auth-refresh.service';
import { TokenStore } from './token-store';

const AUTH_ENDPOINTS = [
  '/auth/login',
  '/auth/register',
  '/auth/refresh',
  '/auth/logout',
];

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const baseUrl = inject(API_BASE_URL);
  const store = inject(TokenStore);
  const refreshService = inject(AuthRefreshService);

  if (!request.url.startsWith(baseUrl)) {
    return next(request);
  }

  const isAuthEndpoint = AUTH_ENDPOINTS.some((path) =>
    request.url.startsWith(`${baseUrl}${path}`),
  );

  const token = store.accessToken();
  const authorizedRequest = request.clone({
    withCredentials: true,
    setHeaders: token ? { Authorization: `Bearer ${token}` } : {},
  });

  return next(authorizedRequest).pipe(
    catchError((error: unknown) => {
      if (
        !(error instanceof HttpErrorResponse) ||
        error.status !== 401 ||
        isAuthEndpoint
      ) {
        return throwError(() => error);
      }

      return refreshService.refresh().pipe(
        switchMap((refreshed) => {
          if (!refreshed) {
            return throwError(() => error);
          }

          return next(
            request.clone({
              withCredentials: true,
              setHeaders: {
                Authorization: `Bearer ${refreshed.accessToken}`,
              },
            }),
          );
        }),
      );
    }),
  );
};
