import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  ORDER_STATUS,
  OrderDto,
  OrderService,
  formatKes,
  orderStatusLabel,
  paymentStatusLabel,
} from '@eshop/shared';

@Component({
  selector: 'app-orders',
  imports: [RouterLink],
  templateUrl: './orders.html',
  styleUrl: './orders.scss',
})
export class Orders implements OnInit {
  private readonly ordersApi = inject(OrderService);

  readonly orders = signal<OrderDto[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly orderStatus = ORDER_STATUS;

  ngOnInit(): void {
    this.ordersApi.getMyOrders().subscribe({
      next: (response) => {
        this.orders.set(response.orders);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('We could not load your orders. Please try again.');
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

  paymentLabel(status: number): string {
    return paymentStatusLabel(status);
  }

  canPay(order: OrderDto): boolean {
    return (
      order.payment.paymentMethod === 1 &&
      (order.status === ORDER_STATUS.AwaitingPayment ||
        order.status === ORDER_STATUS.PaymentFailed)
    );
  }

  badgeClass(status: number): string {
    if (status === ORDER_STATUS.Paid || status === ORDER_STATUS.Delivered) {
      return 'badge badge-success';
    }
    if (status === ORDER_STATUS.PaymentFailed || status === ORDER_STATUS.Cancelled) {
      return 'badge badge-danger';
    }
    if (status === ORDER_STATUS.Shipped || status === ORDER_STATUS.Processing) {
      return 'badge badge-warning';
    }
    return 'badge badge-neutral';
  }
}
