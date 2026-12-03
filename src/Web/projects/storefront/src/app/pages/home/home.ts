import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CatalogService, Product } from '@eshop/shared';
import { ProductCard } from '../../components/product-card';

@Component({
  selector: 'app-home',
  imports: [RouterLink, ProductCard],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home implements OnInit {
  private readonly catalog = inject(CatalogService);

  readonly products = signal<Product[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly categories = computed(() => {
    const seen = new Set<string>();
    const values: string[] = [];

    for (const product of this.products()) {
      for (const category of product.category) {
        if (!seen.has(category)) {
          seen.add(category);
          values.push(category);
        }
      }
    }

    return values.slice(0, 5);
  });

  readonly featured = computed(() => this.products().slice(0, 8));

  ngOnInit(): void {
    this.catalog.getProducts(1, 100).subscribe({
      next: (response) => {
        this.products.set(response.products);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(
          'We could not load the catalogue right now. Please try again.',
        );
        this.loading.set(false);
      },
    });
  }

  categoryIcon(category: string): string {
    const value = category.toLowerCase();
    if (value.includes('phone')) return '📱';
    if (value.includes('home')) return '🏠';
    if (value.includes('kitchen')) return '🍳';
    if (value.includes('camera')) return '📷';
    if (value.includes('appliance')) return '🔌';
    return '🛍️';
  }
}
