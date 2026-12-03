import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import {
  CatalogService,
  CreateProductRequest,
  Product,
  formatKes,
} from '@eshop/shared';

@Component({
  selector: 'app-admin-products',
  imports: [ReactiveFormsModule],
  templateUrl: './admin-products.html',
  styleUrl: './admin-products.scss',
})
export class AdminProducts implements OnInit {
  private readonly catalog = inject(CatalogService);
  private readonly fb = inject(FormBuilder);

  readonly products = signal<Product[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly deletingId = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly formOpen = signal(false);
  readonly editing = signal<Product | null>(null);
  readonly search = signal('');

  readonly imageOptions = [
    'product-1.png',
    'product-2.png',
    'product-3.png',
    'product-4.png',
    'product-5.png',
    'product-6.png',
    'product-7.png',
  ];

  readonly categorySuggestions = [
    'Smart Phone',
    'White Appliances',
    'Home Kitchen',
    'Camera',
  ];

  readonly filtered = computed(() => {
    const query = this.search().trim().toLowerCase();
    if (!query) {
      return this.products();
    }

    return this.products().filter(
      (product) =>
        product.name.toLowerCase().includes(query) ||
        product.description.toLowerCase().includes(query) ||
        product.category.some((category) =>
          category.toLowerCase().includes(query),
        ),
    );
  });

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2)]],
    category: ['', [Validators.required]],
    description: ['', [Validators.required, Validators.minLength(10)]],
    imageFile: ['product-1.png', [Validators.required]],
    price: [0, [Validators.required, Validators.min(1)]],
  });

  ngOnInit(): void {
    this.load();
  }

  price(value: number): string {
    return formatKes(value);
  }

  startCreate(): void {
    this.editing.set(null);
    this.form.reset({
      name: '',
      category: '',
      description: '',
      imageFile: 'product-1.png',
      price: 0,
    });
    this.formOpen.set(true);
    this.error.set(null);
    this.message.set(null);
  }

  startEdit(product: Product): void {
    this.editing.set(product);
    this.form.reset({
      name: product.name,
      category: product.category.join(', '),
      description: product.description,
      imageFile: product.imageFile,
      price: product.price,
    });
    this.formOpen.set(true);
    this.error.set(null);
    this.message.set(null);
  }

  cancelEdit(): void {
    this.formOpen.set(false);
    this.editing.set(null);
    this.form.reset();
  }

  onSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
  }

  save(): void {
    if (this.saving()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('Fill in the product name, category, description and price.');
      return;
    }

    const value = this.form.getRawValue();
    const categories = value.category
      .split(',')
      .map((category) => category.trim())
      .filter((category) => category.length > 0);

    if (categories.length === 0) {
      this.error.set('Add at least one category.');
      return;
    }

    const request: CreateProductRequest = {
      name: value.name.trim(),
      category: categories,
      description: value.description.trim(),
      imageFile: value.imageFile,
      price: Number(value.price),
    };

    this.saving.set(true);
    this.error.set(null);
    this.message.set(null);

    const current = this.editing();
    const operation: Observable<unknown> = current
      ? this.catalog.updateProduct({ id: current.id, ...request })
      : this.catalog.createProduct(request);

    operation.subscribe({
      next: () => {
        this.saving.set(false);
        this.message.set(
          current
            ? `Updated ${request.name}.`
            : `Created ${request.name}.`,
        );
        this.formOpen.set(false);
        this.editing.set(null);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(this.describeError(error));
      },
    });
  }

  remove(product: Product): void {
    if (!globalThis.confirm(`Delete "${product.name}"? This cannot be undone.`)) {
      return;
    }

    this.deletingId.set(product.id);
    this.error.set(null);
    this.message.set(null);

    this.catalog.deleteProduct(product.id).subscribe({
      next: () => {
        this.deletingId.set(null);
        this.message.set(`Deleted ${product.name}.`);
        this.load();
      },
      error: (error: unknown) => {
        this.deletingId.set(null);
        this.error.set(this.describeError(error));
      },
    });
  }

  private load(): void {
    this.loading.set(true);

    this.catalog.getProducts(1, 500).subscribe({
      next: (response) => {
        this.products.set(response.products);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(
          'We could not load the catalogue. Check that the Catalog service is running.',
        );
        this.loading.set(false);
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

      if (error.status === 403) {
        return 'Your account is not allowed to change the catalogue.';
      }

      if (error.status === 0) {
        return 'Could not reach the catalogue API. Check the gateway.';
      }
    }

    return 'The catalogue change could not be saved. Please try again.';
  }
}
