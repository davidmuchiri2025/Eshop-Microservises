import { InjectionToken } from '@angular/core';

/**
 * Browser calls go through the same-origin dev proxy / reverse proxy.
 * SSR overrides this token with an absolute gateway URL.
 */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => '/api',
});
