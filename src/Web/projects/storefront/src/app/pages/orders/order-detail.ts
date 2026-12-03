import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  ORDER_STATUS,
  OrderDto,
  OrderService,
  formatKes,
  orderStatusLabel,
  paymentMethodLabel,
  paymentStatusLabel,
} from '@eshop/shared';

@Component({
  selector: 'app-order-detail',
  imports: [RouterLink],
  templateUrl: './order-detail.html',
  styleUrl: './order-detail.scss',
})
export class OrderDetail implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly ordersApi = inject(OrderService);

  readonly order = signal<OrderDto | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly orderStatus = ORDER_STATUS;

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

  paymentMethod(value: number): string {
    return paymentMethodLabel(value);
  }

  paymentStatus(value: number): string {
    return paymentStatusLabel(value);
  }

  badgeClass(status: number): string {
    if (status === ORDER_STATUS.Paid || status === ORDER_STATUS.Delivered) {
      return 'badge badge-success';
    }
    if (status === ORDER_STATUS.PaymentFailed || status === ORDER_STATUS.Cancelled) {
      return 'badge badge-danger';
    }
    if (status === ORDER_STATUS.AwaitingPayment) {
      return 'badge badge-warning';
    }
    return 'badge badge-neutral';
  }

  canPay(): boolean {
    const order = this.order();
    return (
      !!order &&
      order.payment.paymentMethod === 1 &&
      (order.status === ORDER_STATUS.AwaitingPayment ||
        order.status === ORDER_STATUS.PaymentFailed)
    );
  }

  lineTotal(price: number, quantity: number): string {
    return formatKes(price * quantity);
  }

  productLabel(productId: string): string {
    return `Product ${productId.slice(0, 8).toUpperCase()}`;
  }
}
