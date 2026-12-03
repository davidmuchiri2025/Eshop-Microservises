import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Title } from '@angular/platform-browser';
import {
  CartStore,
  CatalogService,
  Product,
  TokenStore,
  formatKes,
} from '@eshop/shared';

@Component({
  selector: 'app-product-detail',
  imports: [RouterLink],
  templateUrl: './product-detail.html',
  styleUrl: './product-detail.scss',
})
export class ProductDetail implements OnInit {
  private readonly catalog = inject(CatalogService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly title = inject(Title);
  private readonly cart = inject(CartStore);
  readonly store = inject(TokenStore);

  readonly product = signal<Product | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly quantity = signal(1);
  readonly color = signal('Standard');
  readonly adding = signal(false);
  readonly added = signal(false);
  readonly addError = signal<string | null>(null);

  readonly colors = ['Standard', 'Black', 'Silver'];

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.error.set('Product not found.');
      this.loading.set(false);
      return;
    }

    this.catalog.getProduct(id).subscribe({
      next: (response) => {
        this.product.set(response.product);
        this.title.setTitle(`${response.product.name} — Sokoni`);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('This product is not available or has been removed.');
        this.loading.set(false);
      },
    });
  }

  price(): string {
    return formatKes(this.product()?.price ?? 0);
  }

  decrease(): void {
    this.quantity.update((value) => Math.max(1, value - 1));
  }

  increase(): void {
    this.quantity.update((value) => Math.min(20, value + 1));
  }

  async addToCart(): Promise<void> {
    const product = this.product();
    if (!product) return;

    if (!this.store.isAuthenticated()) {
      void this.router.navigate(['/login'], {
        queryParams: { returnUrl: `/products/${product.id}` },
      });
      return;
    }

    this.adding.set(true);
    this.added.set(false);
    this.addError.set(null);

    try {
      await this.cart.add(product, this.quantity(), this.color());
      this.added.set(true);
    } catch {
      this.addError.set('Could not add this product to your basket. Try again.');
    } finally {
      this.adding.set(false);
    }
  }
}
