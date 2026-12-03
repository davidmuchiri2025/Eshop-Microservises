import { Component, OnInit, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { AuthService, TokenStore } from '@eshop/shared';

@Component({
  selector: 'app-admin-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class AdminLogin implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly store = inject(TokenStore);

  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });

  ngOnInit(): void {
    if (this.store.isAdmin()) {
      void this.router.navigate(['/']);
      return;
    }

    if (this.route.snapshot.queryParamMap.get('reason') === 'admin') {
      this.error.set(
        'Administrator access is required for this area. Sign in with an admin account.',
      );
    }
  }

  submit(): void {
    if (this.submitting()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    const value = this.form.getRawValue();
    this.auth
      .login({ email: value.email.trim(), password: value.password })
      .subscribe({
        next: () => {
          this.submitting.set(false);

          if (!this.store.isAdmin()) {
            this.error.set(
              'This account does not have administrator access. Use an admin account to continue.',
            );
            return;
          }

          void this.router.navigate(['/']);
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.error.set(this.describeError(error));
        },
      });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 401) {
        return 'That email and password combination was not recognised.';
      }

      if (error.status === 0) {
        return 'Could not reach the admin API. Check that the gateway is running.';
      }

      const body = error.error as { message?: string; title?: string } | null;
      if (body?.message) return body.message;
      if (body?.title) return body.title;
    }

    return 'We could not sign you in. Please try again.';
  }
}
