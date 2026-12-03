import { Injectable, computed, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class TokenStore {
  private readonly accessTokenSignal = signal<string | null>(null);
  private readonly rolesSignal = signal<string[]>([]);
  private readonly displayNameSignal = signal('');

  readonly accessToken = this.accessTokenSignal.asReadonly();
  readonly roles = this.rolesSignal.asReadonly();
  readonly displayName = this.displayNameSignal.asReadonly();

  readonly isAuthenticated = computed(() => this.accessTokenSignal() !== null);
  readonly isAdmin = computed(() => this.rolesSignal().includes('Admin'));
  readonly isCustomer = computed(() => this.rolesSignal().includes('Customer'));

  setSession(accessToken: string, roles: string[], displayName?: string): void {
    this.accessTokenSignal.set(accessToken);
    this.rolesSignal.set(roles);

    if (displayName) {
      this.displayNameSignal.set(displayName);
    }
  }

  setProfile(displayName: string, roles: string[]): void {
    this.displayNameSignal.set(displayName);
    this.rolesSignal.set(roles);
  }

  clear(): void {
    this.accessTokenSignal.set(null);
    this.rolesSignal.set([]);
    this.displayNameSignal.set('');
  }
}
