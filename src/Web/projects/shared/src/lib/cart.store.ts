import { computed, inject, signal } from '@angular/core';
import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BasketService } from './basket.service';
import { Product, ShoppingCart } from './models';
import { TokenStore } from './token-store';

@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly basketService = inject(BasketService);
  private readonly tokenStore = inject(TokenStore);

  private readonly cartSignal = signal<ShoppingCart | null>(null);
  private readonly loadingSignal = signal(false);
  private readonly errorSignal = signal<string | null>(null);

  readonly cart = this.cartSignal.asReadonly();
  readonly loading = this.loadingSignal.asReadonly();
  readonly error = this.errorSignal.asReadonly();
  readonly itemCount = computed(() =>
    (this.cartSignal()?.items ?? []).reduce(
      (total, item) => total + item.quantity,
      0,
    ),
  );
  readonly totalPrice = computed(() => this.cartSignal()?.totalPrice ?? 0);

  async refresh(): Promise<void> {
    if (!this.tokenStore.isAuthenticated()) {
      this.cartSignal.set(null);
      return;
    }

    this.loadingSignal.set(true);
    this.errorSignal.set(null);

    try {
      const response = await firstValueFrom(this.basketService.getBasket());
      this.cartSignal.set(response.cart);
    } catch {
      this.cartSignal.set(null);
    } finally {
      this.loadingSignal.set(false);
    }
  }

  async add(product: Product, quantity = 1, color = 'Default'): Promise<void> {
    this.errorSignal.set(null);
    await this.ensureLoaded();

    const current = this.cartSignal();
    const items = [...(current?.items ?? [])];
    const existing = items.find((item) => item.productId === product.id);

    if (existing) {
      items[items.indexOf(existing)] = {
        ...existing,
        quantity: existing.quantity + quantity,
      };
    } else {
      items.push({
        productId: product.id,
        productName: product.name,
        price: product.price,
        quantity,
        color,
      });
    }

    await this.save(items);
  }

  async updateQuantity(productId: string, quantity: number): Promise<void> {
    const items = (this.cartSignal()?.items ?? [])
      .map((item) =>
        item.productId === productId
          ? { ...item, quantity: Math.max(0, quantity) }
          : item,
      )
      .filter((item) => item.quantity > 0);

    await this.save(items);
  }

  async remove(productId: string): Promise<void> {
    const items = (this.cartSignal()?.items ?? []).filter(
      (item) => item.productId !== productId,
    );
    await this.save(items);
  }

  async clear(): Promise<void> {
    if (!this.tokenStore.isAuthenticated()) {
      this.cartSignal.set(null);
      return;
    }

    await firstValueFrom(this.basketService.deleteBasket());
    this.cartSignal.set(null);
  }

  reset(): void {
    this.cartSignal.set(null);
    this.errorSignal.set(null);
  }

  private async ensureLoaded(): Promise<void> {
    if (this.cartSignal() || !this.tokenStore.isAuthenticated()) {
      return;
    }

    await this.refresh();
  }

  private async save(items: ShoppingCart['items']): Promise<void> {
    if (!this.tokenStore.isAuthenticated()) {
      throw new Error('Please sign in to use the basket.');
    }

    const cart: ShoppingCart = {
      userName: '',
      items,
      totalPrice: items.reduce(
        (total, item) => total + item.price * item.quantity,
        0,
      ),
    };

    await firstValueFrom(this.basketService.storeBasket(cart));
    await this.refresh();
  }
}
