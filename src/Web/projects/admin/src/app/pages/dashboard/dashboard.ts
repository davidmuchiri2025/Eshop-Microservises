import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import {
  ORDER_STATUS,
  OrderDto,
  OrderService,
  Product,
  CatalogService,
  formatKes,
  orderStatusLabel,
} from '@eshop/shared';

@Component({
  selector: 'app-admin-dashboard',
  imports: [RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class AdminDashboard implements OnInit {
  private readonly catalog = inject(CatalogService);
  private readonly ordersApi = inject(OrderService);

  readonly products = signal<Product[]>([]);
  readonly orders = signal<OrderDto[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly categories = computed(() => {
    const names = new Set<string>();
    for (const product of this.products()) {
      for (const category of product.category) {
        names.add(category);
      }
    }
    return names.size;
  });

  readonly awaitingPayment = computed(
    () =>
      this.orders().filter(
        (order) => order.status === ORDER_STATUS.AwaitingPayment,
      ).length,
  );

  readonly inProgress = computed(
    () =>
      this.orders().filter(
        (order) =>
          order.status === ORDER_STATUS.Paid ||
          order.status === ORDER_STATUS.Processing ||
          order.status === ORDER_STATUS.Packed ||
          order.status === ORDER_STATUS.Shipped,
      ).length,
  );

  readonly revenue = computed(() =>
    this.orders()
      .filter(
        (order) =>
          order.status === ORDER_STATUS.Paid ||
          order.status === ORDER_STATUS.Processing ||
          order.status === ORDER_STATUS.Packed ||
          order.status === ORDER_STATUS.Shipped ||
          order.status === ORDER_STATUS.Delivered,
      )
      .reduce((total, order) => total + order.payment.amount, 0),
  );

  readonly recentOrders = computed(() => this.orders().slice(0, 6));

  readonly lowStock = computed(() => this.products().slice(0, 5));

  ngOnInit(): void {
    forkJoin({
      products: this.catalog.getProducts(1, 500),
      orders: this.ordersApi.getAdminOrders(0, 200),
    }).subscribe({
      next: ({ products, orders }) => {
        this.products.set(products.products);
        this.orders.set(orders.orders.data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(
          'We could not load the dashboard. Check that the API gateway and services are running.',
        );
        this.loading.set(false);
      },
    });
  }

  price(value: number): string {
    return formatKes(value);
  }

  statusLabel(status: number): string {
    return orderStatusLabel(status);
  }

  badgeClass(status: number): string {
    if (status === ORDER_STATUS.Paid || status === ORDER_STATUS.Delivered) {
      return 'badge badge-success';
    }
    if (
      status === ORDER_STATUS.PaymentFailed ||
      status === ORDER_STATUS.Cancelled ||
      status === ORDER_STATUS.Refunded ||
      status === ORDER_STATUS.Returned
    ) {
      return 'badge badge-danger';
    }
    if (
      status === ORDER_STATUS.Processing ||
      status === ORDER_STATUS.Packed ||
      status === ORDER_STATUS.Shipped
    ) {
      return 'badge badge-warning';
    }
    return 'badge badge-neutral';
  }
}
