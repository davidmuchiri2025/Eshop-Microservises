import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartStore, formatKes } from '@eshop/shared';

@Component({
  selector: 'app-cart',
  imports: [RouterLink],
  templateUrl: './cart.html',
  styleUrl: './cart.scss',
})
export class Cart implements OnInit {
  readonly cart = inject(CartStore);
  readonly busyItem = signal<string | null>(null);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    void this.cart.refresh();
  }

  price(value: number): string {
    return formatKes(value);
  }

  async changeQuantity(productId: string, quantity: number): Promise<void> {
    if (quantity < 1) {
      await this.remove(productId);
      return;
    }

    this.busyItem.set(productId);
    this.error.set(null);

    try {
      await this.cart.updateQuantity(productId, quantity);
    } catch {
      this.error.set('Could not update your basket. Please try again.');
    } finally {
      this.busyItem.set(null);
    }
  }

  async remove(productId: string): Promise<void> {
    this.busyItem.set(productId);
    this.error.set(null);

    try {
      await this.cart.remove(productId);
    } catch {
      this.error.set('Could not remove the item. Please try again.');
    } finally {
      this.busyItem.set(null);
    }
  }

  async clear(): Promise<void> {
    this.error.set(null);
    try {
      await this.cart.clear();
    } catch {
      this.error.set('Could not clear your basket. Please try again.');
    }
  }
}
