import { Component, effect, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService, CartStore, TokenStore } from '@eshop/shared';

@Component({
  selector: 'app-header',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './header.html',
  styleUrl: './header.scss',
})
export class Header {
  readonly store = inject(TokenStore);
  readonly cart = inject(CartStore);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly menuOpen = signal(false);

  constructor() {
    effect(() => {
      if (this.store.isAuthenticated()) {
        void this.cart.refresh();
      } else {
        this.cart.reset();
      }
    });
  }

  toggleMenu(): void {
    this.menuOpen.update((open) => !open);
  }

  closeMenu(): void {
    this.menuOpen.set(false);
  }

  logout(): void {
    this.auth.logout().subscribe(() => {
      this.cart.reset();
      this.closeMenu();
      void this.router.navigate(['/']);
    });
  }
}
