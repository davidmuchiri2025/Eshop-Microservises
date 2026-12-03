import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { TokenStore } from './token-store';

export const authGuard: CanActivateFn = (_route, state) => {
  const store = inject(TokenStore);
  const router = inject(Router);

  return store.isAuthenticated()
    ? true
    : router.createUrlTree(['/login'], {
        queryParams: { returnUrl: state.url },
      });
};

export const customerGuard: CanActivateFn = (_route, state) => {
  const store = inject(TokenStore);
  const router = inject(Router);

  if (!store.isAuthenticated()) {
    return router.createUrlTree(['/login'], {
      queryParams: { returnUrl: state.url },
    });
  }

  return store.isCustomer()
    ? true
    : router.createUrlTree(['/']);
};

export const adminGuard: CanActivateFn = (_route, state) => {
  const store = inject(TokenStore);
  const router = inject(Router);

  if (!store.isAuthenticated()) {
    return router.createUrlTree(['/login'], {
      queryParams: { returnUrl: state.url },
    });
  }

  return store.isAdmin()
    ? true
    : router.createUrlTree(['/login'], {
        queryParams: { returnUrl: state.url, reason: 'admin' },
      });
};

export const guestGuard: CanActivateFn = () => {
  const store = inject(TokenStore);
  const router = inject(Router);

  return store.isAuthenticated() ? router.createUrlTree(['/']) : true;
};
