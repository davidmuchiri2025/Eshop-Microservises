import { Component, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '@eshop/shared';

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: './auth.scss',
})
export class Register {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);
  readonly showPassword = signal(false);

  readonly form = this.fb.nonNullable.group(
    {
      displayName: ['', [Validators.maxLength(80)]],
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(8)]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: [passwordsMatch] },
  );

  readonly passwordHint = computed(() =>
    this.showPassword()
      ? 'At least 8 characters.'
      : 'Use at least 8 characters.',
  );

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
      .register({
        email: value.email.trim(),
        password: value.password,
        displayName: value.displayName.trim() || undefined,
      })
      .subscribe({
        next: () => {
          this.submitting.set(false);
          void this.router.navigate(['/']);
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.error.set(this.describeError(error));
        },
      });
  }

  togglePassword(): void {
    this.showPassword.update((shown) => !shown);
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

    return 'We could not create your account. Please try again.';
  }
}

function passwordsMatch(control: AbstractControl): ValidationErrors | null {
  const password = control.get('password')?.value;
  const confirmation = control.get('confirmPassword')?.value;
  return password && confirmation && password !== confirmation
    ? { passwordsMismatch: true }
    : null;
}
