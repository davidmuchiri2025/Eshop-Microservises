import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import {
  ORDER_STATUS,
  ORDER_STATUS_OPTIONS,
  OrderDto,
  OrderService,
  formatKes,
  orderStatusLabel,
  paymentMethodLabel,
} from '@eshop/shared';

@Component({
  selector: 'app-admin-orders',
  imports: [RouterLink],
  templateUrl: './admin-orders.html',
  styleUrl: './admin-orders.scss',
})
export class AdminOrders implements OnInit {
  private readonly ordersApi = inject(OrderService);

  readonly orders = signal<OrderDto[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly updatingId = signal<string | null>(null);
  readonly query = signal('');
  readonly statusFilter = signal<number | null>(null);

  readonly statusOptions = ORDER_STATUS_OPTIONS;

  readonly counts = computed(() => {
    const values = new Map<number, number>();
    for (const order of this.orders()) {
      values.set(order.status, (values.get(order.status) ?? 0) + 1);
    }
    return values;
  });

  readonly filtered = computed(() => {
    const query = this.query().trim().toLowerCase();
    const status = this.statusFilter();

    return this.orders().filter((order) => {
      const matchesStatus = status === null || order.status === status;
      const matchesQuery =
        !query ||
        order.orderName.toLowerCase().includes(query) ||
        order.shippingAddress.firstName.toLowerCase().includes(query) ||
        order.shippingAddress.lastName.toLowerCase().includes(query) ||
        order.shippingAddress.phoneNumber.toLowerCase().includes(query) ||
        order.shippingAddress.city.toLowerCase().includes(query);

      return matchesStatus && matchesQuery;
    });
  });

  ngOnInit(): void {
    this.load();
  }

  price(value: number): string {
    return formatKes(value);
  }

  statusLabel(status: number): string {
    return orderStatusLabel(status);
  }

  paymentLabel(method: number): string {
    return paymentMethodLabel(method);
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

  onSearch(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }

  filterStatus(status: number | null): void {
    this.statusFilter.set(status);
  }

  changeStatus(order: OrderDto, event: Event): void {
    const status = Number((event.target as HTMLSelectElement).value);

    if (status === order.status || this.updatingId()) {
      return;
    }

    this.updatingId.set(order.id);
    this.error.set(null);
    this.message.set(null);

    this.ordersApi.updateOrder({ ...order, status }).subscribe({
      next: () => {
        this.orders.update((orders) =>
          orders.map((item) =>
            item.id === order.id ? { ...item, status } : item,
          ),
        );
        this.updatingId.set(null);
        this.message.set(
          `${order.orderName} moved to ${orderStatusLabel(status)}.`,
        );
      },
      error: (error: unknown) => {
        this.updatingId.set(null);
        this.error.set(this.describeError(error));
      },
    });
  }

  private load(): void {
    this.loading.set(true);

    this.ordersApi.getAdminOrders(0, 200).subscribe({
      next: (response) => {
        this.orders.set(response.orders.data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(
          'We could not load orders. Check that the Ordering service is running.',
        );
        this.loading.set(false);
      },
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 403) {
        return 'Your account is not allowed to update orders.';
      }

      if (error.status === 0) {
        return 'Could not reach the ordering API. Check the gateway.';
      }

      const body = error.error as { message?: string; title?: string } | null;
      if (body?.message) return body.message;
      if (body?.title) return body.title;
    }

    return 'The order status could not be updated. Please try again.';
  }
}
