import { Component, OnInit, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  ORDER_STATUS,
  ORDER_STATUS_OPTIONS,
  OrderDto,
  OrderService,
  formatKes,
  orderStatusLabel,
  paymentMethodLabel,
  paymentStatusLabel,
} from '@eshop/shared';

@Component({
  selector: 'app-admin-order-detail',
  imports: [RouterLink],
  templateUrl: './admin-order-detail.html',
  styleUrl: './admin-order-detail.scss',
})
export class AdminOrderDetail implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly ordersApi = inject(OrderService);

  readonly order = signal<OrderDto | null>(null);
  readonly loading = signal(true);
  readonly updating = signal(false);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly selectedStatus = signal<number>(ORDER_STATUS.AwaitingPayment);

  readonly statusOptions = ORDER_STATUS_OPTIONS;

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.error.set('Order reference is missing.');
      this.loading.set(false);
      return;
    }

    this.ordersApi.getById(id).subscribe({
      next: (response) => {
        this.order.set(response.order);
        this.selectedStatus.set(response.order.status);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('We could not find this order.');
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

  paymentLabel(method: number): string {
    return paymentMethodLabel(method);
  }

  paymentStatus(status: number): string {
    return paymentStatusLabel(status);
  }

  onStatusChange(event: Event): void {
    this.selectedStatus.set(Number((event.target as HTMLSelectElement).value));
  }

  saveStatus(): void {
    const order = this.order();
    const status = this.selectedStatus();

    if (!order || this.updating() || status === order.status) {
      return;
    }

    this.updating.set(true);
    this.error.set(null);
    this.message.set(null);

    this.ordersApi.updateOrder({ ...order, status }).subscribe({
      next: () => {
        this.order.set({ ...order, status });
        this.updating.set(false);
        this.message.set(`Order moved to ${orderStatusLabel(status)}.`);
      },
      error: (error: unknown) => {
        this.updating.set(false);
        this.error.set(this.describeError(error));
      },
    });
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

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 403) {
        return 'Your account is not allowed to update this order.';
      }

      const body = error.error as { message?: string; title?: string } | null;
      if (body?.message) return body.message;
      if (body?.title) return body.title;
    }

    return 'The order status could not be updated. Please try again.';
  }
}
