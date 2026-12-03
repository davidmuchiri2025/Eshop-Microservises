import { Component, OnInit, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import {
  AuthService,
  BasketCheckoutDto,
  BasketService,
  CartStore,
  KENYA_COUNTIES,
  PAYMENT_METHOD,
  formatKes,
} from '@eshop/shared';

@Component({
  selector: 'app-checkout',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './checkout.html',
  styleUrl: './checkout.scss',
})
export class Checkout implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly basket = inject(BasketService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly cart = inject(CartStore);

  readonly counties = KENYA_COUNTIES;
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);
  readonly paymentMethod = PAYMENT_METHOD;

  readonly form = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName: ['', [Validators.required, Validators.minLength(2)]],
    emailAddress: ['', [Validators.required, Validators.email]],
    phoneNumber: [
      '',
      [
        Validators.required,
        Validators.pattern(/^(?:\+?254|0)(?:7|1)\d{8}$/),
      ],
    ],
    addressLine: ['', [Validators.required, Validators.minLength(4)]],
    city: ['', [Validators.required]],
    county: ['Nairobi', [Validators.required]],
    postalCode: [''],
    paymentMethod: [PAYMENT_METHOD.Mpesa, [Validators.required]],
  });

  ngOnInit(): void {
    void this.cart.refresh();

    this.auth.me().subscribe({
      next: (profile) => {
        const emailControl = this.form.controls.emailAddress;
        if (!emailControl.value && profile.email) {
          emailControl.patchValue(profile.email);
        }
      },
      error: () => {
        // The checkout form still works if the profile lookup fails.
      },
    });
  }

  price(value: number): string {
    return formatKes(value);
  }

  submit(): void {
    if (this.submitting()) return;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('Please fill in the required delivery details.');
      return;
    }

    const cart = this.cart.cart();
    if (!cart || cart.items.length === 0) {
      this.error.set('Your basket is empty.');
      return;
    }

    const value = this.form.getRawValue();
    if (value.paymentMethod !== PAYMENT_METHOD.Mpesa) {
      this.error.set(
        'Card and PayPal checkout are not available yet. Please choose M-Pesa.',
      );
      return;
    }

    const details: BasketCheckoutDto = {
      userName: '',
      customerId: '00000000-0000-0000-0000-000000000000',
      firstName: value.firstName.trim(),
      lastName: value.lastName.trim(),
      emailAddress: value.emailAddress.trim(),
      phoneNumber: value.phoneNumber.trim(),
      addressLine: value.addressLine.trim(),
      city: value.city.trim(),
      county: value.county,
      country: 'Kenya',
      postalCode: value.postalCode.trim() || null,
      paymentMethod: value.paymentMethod,
    };

    this.submitting.set(true);
    this.error.set(null);

    this.basket.checkout(details).subscribe({
      next: (response) => {
        this.submitting.set(false);

        if (!response.isSuccess || !response.orderId) {
          this.error.set(
            'We could not start the order. Please check your basket and try again.',
          );
          return;
        }

        void this.router.navigate(['/payment', response.orderId]);
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.error.set(this.describeError(error));
      },
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const body = error.error as
        | { message?: string; title?: string; errors?: string[] | Record<string, string[]> }
        | null;

      if (body?.message) return body.message;
      if (body?.title) return body.title;

      if (body?.errors) {
        if (Array.isArray(body.errors)) return body.errors.join(' ');
        const messages = Object.values(body.errors).flat();
        if (messages.length > 0) return messages.join(' ');
      }

      if (error.status === 0) {
        return 'Could not reach the shop. Check your connection and try again.';
      }
    }

    return 'We could not place your order. Please try again.';
  }
}
