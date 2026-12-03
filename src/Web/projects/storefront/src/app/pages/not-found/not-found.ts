import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  template: `
    <div class="page container">
      <div class="not-found">
        <span class="code">404</span>
        <span class="eyebrow">Page not found</span>
        <h1>This shelf is empty.</h1>
        <p>
          The page you were looking for may have moved, or the product is no
          longer available.
        </p>
        <div class="actions">
          <a routerLink="/" class="btn btn-primary">Back home</a>
          <a routerLink="/products" class="btn btn-ghost">Browse the shop</a>
        </div>
      </div>
    </div>
  `,
  styles: `
    .not-found {
      display: grid;
      min-height: 52vh;
      place-items: center;
      padding: 4rem 1.5rem;
      text-align: center;
    }

    .code {
      color: var(--amber-500);
      font-family: var(--font-display);
      font-size: clamp(4rem, 12vw, 8rem);
      font-weight: 800;
      letter-spacing: -0.08em;
      line-height: 0.9;
      opacity: 0.4;
    }

    h1 {
      margin: 1rem 0 0.7rem;
    }

    p {
      max-width: 42ch;
      margin: 0;
      color: var(--ink-500);
    }

    .actions {
      display: flex;
      flex-wrap: wrap;
      justify-content: center;
      gap: 0.65rem;
      margin-top: 1.6rem;
    }
  `,
})
export class NotFound {}
