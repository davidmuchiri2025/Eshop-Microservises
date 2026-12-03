import {
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { CatalogService, Product } from '@eshop/shared';
import { ProductCard } from '../../components/product-card';

@Component({
  selector: 'app-product-list',
  imports: [ProductCard],
  templateUrl: './product-list.html',
  styleUrl: './product-list.scss',
})
export class ProductList implements OnInit {
  private readonly catalog = inject(CatalogService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly products = signal<Product[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly selectedCategory = signal('');
  readonly search = signal('');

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

    return values.sort();
  });

  readonly filtered = computed(() => {
    const category = this.selectedCategory().toLowerCase();
    const query = this.search().trim().toLowerCase();

    return this.products().filter((product) => {
      const matchesCategory =
        !category ||
        product.category.some((item) => item.toLowerCase() === category);
      const matchesSearch =
        !query ||
        product.name.toLowerCase().includes(query) ||
        product.description.toLowerCase().includes(query) ||
        product.category.some((item) => item.toLowerCase().includes(query));

      return matchesCategory && matchesSearch;
    });
  });

  ngOnInit(): void {
    this.route.queryParamMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        this.selectedCategory.set(params.get('category') ?? '');
      });

    this.catalog.getProducts(1, 100).subscribe({
      next: (response) => {
        this.products.set(response.products);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(
          'We could not load the catalogue. Check your connection and try again.',
        );
        this.loading.set(false);
      },
    });
  }

  selectCategory(category: string): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { category: category || null },
      queryParamsHandling: 'merge',
    });
  }

  onSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
  }

  clearFilters(): void {
    this.search.set('');
    this.selectedCategory.set('');
    void this.router.navigate(['/products']);
  }
}
