import { Routes } from '@angular/router';
import { customerGuard, guestGuard } from '@eshop/shared';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/home/home').then((module) => module.Home),
    title: 'Sokoni — Everyday shopping, delivered in Kenya',
  },
  {
    path: 'products',
    loadComponent: () =>
      import('./pages/products/product-list').then(
        (module) => module.ProductList,
      ),
    title: 'Shop all products — Sokoni',
  },
  {
    path: 'products/:id',
    loadComponent: () =>
      import('./pages/products/product-detail').then(
        (module) => module.ProductDetail,
      ),
    title: 'Product — Sokoni',
  },
  {
    path: 'cart',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./pages/cart/cart').then((module) => module.Cart),
    title: 'Your basket — Sokoni',
  },
  {
    path: 'checkout',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./pages/checkout/checkout').then((module) => module.Checkout),
    title: 'Checkout — Sokoni',
  },
  {
    path: 'payment/:orderId',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./pages/payment/payment').then((module) => module.Payment),
    title: 'Complete payment — Sokoni',
  },
  {
    path: 'orders',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./pages/orders/orders').then((module) => module.Orders),
    title: 'Your orders — Sokoni',
  },
  {
    path: 'orders/:id',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./pages/orders/order-detail').then(
        (module) => module.OrderDetail,
      ),
    title: 'Order details — Sokoni',
  },
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./pages/auth/login').then((module) => module.Login),
    title: 'Sign in — Sokoni',
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./pages/auth/register').then((module) => module.Register),
    title: 'Create an account — Sokoni',
  },
  {
    path: '**',
    loadComponent: () =>
      import('./pages/not-found/not-found').then((module) => module.NotFound),
    title: 'Page not found — Sokoni',
  },
];
