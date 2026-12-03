import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Product, formatKes } from '@eshop/shared';

@Component({
  selector: 'app-product-card',
  imports: [RouterLink],
  template: `
    <a class="product-card" [routerLink]="['/products', product().id]">
      <div class="product-media">
        <img
          [src]="'/images/' + product().imageFile"
          [alt]="product().name"
          loading="lazy"
          (error)="onImageError($event)"
        />
        <span class="product-category">{{ product().category[0] }}</span>
      </div>
      <div class="product-body">
        <h3>{{ product().name }}</h3>
        <p>{{ product().description }}</p>
        <div class="product-foot">
          <strong>{{ price() }}</strong>
          <span class="product-arrow" aria-hidden="true">→</span>
        </div>
      </div>
    </a>
  `,
  styles: `
    .product-card {
      display: flex;
      height: 100%;
      flex-direction: column;
      overflow: hidden;
      border: 1px solid var(--line);
      border-radius: var(--radius-lg);
      background: #fff;
      box-shadow: var(--shadow-sm);
      transition:
        transform 180ms ease,
        box-shadow 180ms ease;
    }

    .product-card:hover {
      transform: translateY(-4px);
      box-shadow: var(--shadow-lg);
    }

    .product-media {
      position: relative;
      aspect-ratio: 4 / 3;
      overflow: hidden;
      background: var(--green-50);
    }

    .product-media img {
      width: 100%;
      height: 100%;
      object-fit: cover;
      transition: transform 300ms ease;
    }

    .product-card:hover .product-media img {
      transform: scale(1.04);
    }

    .product-category {
      position: absolute;
      top: 0.7rem;
      left: 0.7rem;
      padding: 0.25rem 0.55rem;
      border-radius: 999px;
      background: rgba(255, 253, 248, 0.92);
      color: var(--green-800);
      font-size: 0.66rem;
      font-weight: 800;
      letter-spacing: 0.05em;
      text-transform: uppercase;
    }

    .product-body {
      display: flex;
      flex: 1;
      flex-direction: column;
      padding: 1rem 1.05rem 1.1rem;
    }

    h3 {
      margin: 0 0 0.3rem;
      color: var(--ink-900);
      font-size: 1rem;
      letter-spacing: -0.02em;
    }

    p {
      display: -webkit-box;
      overflow: hidden;
      margin: 0 0 1rem;
      color: var(--ink-500);
      font-size: 0.8rem;
      line-height: 1.55;
      -webkit-box-orient: vertical;
      -webkit-line-clamp: 2;
    }

    .product-foot {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-top: auto;
    }

    strong {
      color: var(--green-900);
      font-size: 1.05rem;
      letter-spacing: -0.02em;
    }

    .product-arrow {
      display: grid;
      width: 28px;
      height: 28px;
      place-items: center;
      border-radius: 50%;
      background: var(--amber-100);
      color: var(--green-900);
      font-size: 0.9rem;
      transition: transform 180ms ease;
    }

    .product-card:hover .product-arrow {
      transform: translateX(3px);
    }
  `,
})
export class ProductCard {
  readonly product = input.required<Product>();

  price(): string {
    return formatKes(this.product().price);
  }

  onImageError(event: Event): void {
    const image = event.target as HTMLImageElement;
    image.style.display = 'none';
  }
}
