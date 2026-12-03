import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-footer',
  imports: [RouterLink],
  template: `
    <footer class="site-footer">
      <div class="container footer-grid">
        <div>
          <a routerLink="/" class="footer-brand">sokoni<span>.</span></a>
          <p>Curated everyday products, fair prices and reliable delivery across Kenya.</p>
        </div>
        <div>
          <h3>Shop</h3>
          <a routerLink="/products">All products</a>
          <a routerLink="/products" [queryParams]="{ category: 'Smart Phone' }">Phones</a>
          <a routerLink="/products" [queryParams]="{ category: 'Home Kitchen' }">Home & kitchen</a>
        </div>
        <div>
          <h3>Help</h3>
          <a routerLink="/orders">Track an order</a>
          <a routerLink="/cart">Your basket</a>
          <a routerLink="/login">Sign in</a>
        </div>
        <div>
          <h3>Delivery & payment</h3>
          <p class="small">Nairobi same-day where available. Countrywide delivery in 2–5 working days.</p>
          <p class="small">M-Pesa · Card checkout coming soon</p>
        </div>
      </div>
      <div class="container footer-bottom">
        <span>© {{ year }} Sokoni Kenya</span>
        <span>Prices in KES · VAT inclusive</span>
      </div>
    </footer>
  `,
  styles: `
    .site-footer {
      margin-top: 5rem;
      padding-top: 3.5rem;
      background: var(--green-950);
      color: #cfe2d6;
    }

    .footer-grid {
      display: grid;
      grid-template-columns: 1.6fr 1fr 1fr 1.4fr;
      gap: 2rem;
      padding-bottom: 2.5rem;
    }

    .footer-brand {
      display: inline-block;
      margin-bottom: 0.7rem;
      color: #fff;
      font-family: var(--font-display);
      font-size: 1.7rem;
      font-weight: 800;
      letter-spacing: -0.06em;
    }

    .footer-brand span {
      color: var(--amber-500);
    }

    h3 {
      margin: 0 0 0.8rem;
      color: #fff;
      font-size: 0.82rem;
      letter-spacing: 0.08em;
      text-transform: uppercase;
    }

    a,
    p {
      color: #b8d0c1;
      font-size: 0.86rem;
      line-height: 1.7;
    }

    a {
      display: block;
      margin-bottom: 0.4rem;
    }

    a:hover {
      color: #fff;
    }

    .small {
      font-size: 0.8rem;
    }

    .footer-bottom {
      display: flex;
      justify-content: space-between;
      gap: 1rem;
      padding-block: 1.2rem;
      border-top: 1px solid rgba(255, 255, 255, 0.12);
      color: #8fae9d;
      font-size: 0.74rem;
    }

    @media (max-width: 760px) {
      .footer-grid {
        grid-template-columns: 1fr 1fr;
      }
    }

    @media (max-width: 480px) {
      .footer-grid {
        grid-template-columns: 1fr;
      }

      .footer-bottom {
        flex-direction: column;
      }
    }
  `,
})
export class Footer {
  readonly year = new Date().getFullYear();
}
