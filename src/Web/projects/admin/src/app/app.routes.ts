import { Routes } from '@angular/router';
import { adminGuard } from '@eshop/shared';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () =>
      import('./pages/login/login').then((module) => module.AdminLogin),
    title: 'Admin sign in — Sokoni',
  },
  {
    path: '',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./layout/admin-layout').then((module) => module.AdminLayout),
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./pages/dashboard/dashboard').then(
            (module) => module.AdminDashboard,
          ),
        title: 'Dashboard — Sokoni Admin',
      },
      {
        path: 'products',
        loadComponent: () =>
          import('./pages/products/admin-products').then(
            (module) => module.AdminProducts,
          ),
        title: 'Products — Sokoni Admin',
      },
      {
        path: 'orders',
        loadComponent: () =>
          import('./pages/orders/admin-orders').then(
            (module) => module.AdminOrders,
          ),
        title: 'Orders — Sokoni Admin',
      },
      {
        path: 'orders/:id',
        loadComponent: () =>
          import('./pages/orders/admin-order-detail').then(
            (module) => module.AdminOrderDetail,
          ),
        title: 'Order details — Sokoni Admin',
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
