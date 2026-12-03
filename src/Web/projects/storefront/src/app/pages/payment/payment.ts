import {
  Component,
  OnDestroy,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  ORDER_STATUS,
  OrderDto,
  OrderService,
  PAYMENT_METHOD,
  PaymentResponse,
  PaymentService,
  formatKes,
} from '@eshop/shared';

@Component({
  selector: 'app-payment',
  imports: [RouterLink],
  templateUrl: './payment.html',
  styleUrl: './payment.scss',
})
export class Payment implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly orders = inject(OrderService);
  private readonly paymentsApi = inject(PaymentService);

  readonly order = signal<OrderDto | null>(null);
  readonly payments = signal<PaymentResponse[]>([]);
  readonly loading = signal(true);
  readonly orderPending = signal(false);
  readonly initiating = signal(false);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly phone = signal('');
  readonly success = signal(false);

  readonly orderStatus = ORDER_STATUS;
  readonly paymentMethod = PAYMENT_METHOD;

  readonly latestPayment = computed<PaymentResponse | null>(
    () => this.payments()[0] ?? null,
  );
  readonly isMpesaOrder = computed(
    () => this.order()?.payment.paymentMethod === PAYMENT_METHOD.Mpesa,
  );
  readonly canPay = computed(() => {
    const order = this.order();
    return (
      !!order &&
      order.payment.paymentMethod === PAYMENT_METHOD.Mpesa &&
      (order.status === ORDER_STATUS.AwaitingPayment ||
        order.status === ORDER_STATUS.PaymentFailed) &&
      !this.success()
    );
  });

  private readonly orderId = this.route.snapshot.paramMap.get('orderId') ?? '';
  private orderAttempts = 0;
  private pollAttempts = 0;
  private orderTimer?: ReturnType<typeof setTimeout>;
  private pollTimer?: ReturnType<typeof setInterval>;

  ngOnInit(): void {
    if (!this.orderId) {
      this.loading.set(false);
      this.error.set('The order reference is missing.');
      return;
    }

    this.loadOrder();
  }

  ngOnDestroy(): void {
    this.stopTimers();
  }

  price(value: number): string {
    return formatKes(value);
  }

  onPhoneInput(event: Event): void {
    this.phone.set((event.target as HTMLInputElement).value);
  }

  retryLoad(): void {
    this.error.set(null);
    this.orderPending.set(true);
    this.loading.set(true);
    this.orderAttempts = 0;
    this.loadOrder();
  }

  pay(): void {
    const order = this.order();
    if (!order || this.initiating()) return;

    if (!this.phone().trim()) {
      this.error.set('Enter the M-Pesa phone number to receive the prompt.');
      return;
    }

    this.initiating.set(true);
    this.error.set(null);
    this.message.set(null);

    this.paymentsApi
      .initiateMpesa(order.id, this.phone().trim())
      .subscribe({
        next: (response) => {
          this.initiating.set(false);
          this.message.set(response.customerMessage);
          this.startPolling(response.paymentId);
          this.loadPayments();
        },
        error: (error: unknown) => {
          this.initiating.set(false);
          this.error.set(this.describeError(error));
        },
      });
  }

  private loadOrder(): void {
    this.orders.getById(this.orderId).subscribe({
      next: (response) => {
        this.order.set(response.order);
        this.loading.set(false);
        this.orderPending.set(false);
        this.phone.set(response.order.shippingAddress.phoneNumber || '');

        if (
          response.order.payment.status === 1 ||
          response.order.status === ORDER_STATUS.Paid
        ) {
          this.success.set(true);
        }

        this.loadPayments();
      },
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 404) {
          this.orderAttempts += 1;

          if (this.orderAttempts < 15) {
            this.orderPending.set(true);
            this.loading.set(false);
            this.orderTimer = setTimeout(() => this.loadOrder(), 1000);
            return;
          }

          this.loading.set(false);
          this.orderPending.set(false);
          this.error.set(
            'Your order is taking longer than expected to appear. Please check your orders in a moment.',
          );
          return;
        }

        this.loading.set(false);
        this.orderPending.set(false);
        this.error.set(this.describeError(error));
      },
    });
  }

  private loadPayments(): void {
    if (!this.order()) return;

    this.paymentsApi.getOrderPayments(this.orderId).subscribe({
      next: (response) => {
        this.payments.set(response.payments);

        const active = response.payments.find(
          (payment) => payment.status === 'Processing' || payment.status === 'Pending',
        );

        if (active && !this.pollTimer) {
          this.startPolling(active.id);
        }

        const succeeded = response.payments.find(
          (payment) => payment.status === 'Succeeded',
        );

        if (succeeded) {
          this.success.set(true);
          this.message.set(
            `Payment received. M-Pesa receipt ${succeeded.receiptNumber ?? succeeded.providerReference ?? ''}.`,
          );
        }
      },
      error: () => {
        // Payment history is best effort; the order still renders.
      },
    });
  }

  private startPolling(paymentId: string): void {
    this.stopPolling();
    this.pollAttempts = 0;

    this.pollTimer = setInterval(() => {
      this.pollAttempts += 1;

      if (this.pollAttempts > 100) {
        this.stopPolling();
        this.message.set(
          'The M-Pesa request is taking longer than usual. Check your orders shortly.',
        );
        return;
      }

      this.paymentsApi.getPayment(paymentId).subscribe({
        next: (payment) => {
          this.payments.update((current) => [
            payment,
            ...current.filter((item) => item.id !== payment.id),
          ]);

          if (payment.status === 'Succeeded') {
            this.success.set(true);
            this.initiating.set(false);
            this.message.set(
              `Payment received. M-Pesa receipt ${payment.receiptNumber ?? payment.providerReference ?? ''}.`,
            );
            this.stopPolling();
            this.refreshOrderStatus();
          } else if (payment.status === 'Failed' || payment.status === 'Cancelled') {
            this.initiating.set(false);
            this.error.set(
              payment.failureReason ||
                'The M-Pesa payment was not completed. You can try again.',
            );
            this.stopPolling();
            this.refreshOrderStatus();
          }
        },
        error: () => {
          // Keep polling; transient failures are expected while Safaricom processes.
        },
      });
    }, 3000);
  }

  private refreshOrderStatus(): void {
    this.orders.getById(this.orderId).subscribe({
      next: (response) => this.order.set(response.order),
      error: () => {
        // The next page load will show the final state.
      },
    });
  }

  private stopPolling(): void {
    if (this.pollTimer) {
      clearInterval(this.pollTimer);
      this.pollTimer = undefined;
    }
  }

  private stopTimers(): void {
    this.stopPolling();
    if (this.orderTimer) {
      clearTimeout(this.orderTimer);
      this.orderTimer = undefined;
    }
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const body = error.error as { message?: string; title?: string } | null;
      if (body?.message) return body.message;
      if (body?.title) return body.title;

      if (error.status === 409) {
        return 'A payment is already in progress for this order. Check your phone or wait a moment.';
      }

      if (error.status === 503) {
        return 'M-Pesa is not configured yet. Please contact the shop.';
      }

      if (error.status === 0) {
        return 'Could not reach the payment service. Check your connection and try again.';
      }
    }

    return 'We could not start the M-Pesa payment. Please try again.';
  }
}
