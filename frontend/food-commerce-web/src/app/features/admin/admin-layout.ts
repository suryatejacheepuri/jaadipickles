import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Logo } from '../../shared/ui/brand';

@Component({
  selector: 'jp-admin-layout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Logo],
  template: `
    <div class="admin-shell" data-testid="admin-shell">
      <aside class="admin-nav" aria-label="Administration">
        <div class="admin-nav__brand">
          <jp-logo />
          <p class="jp-small jp-muted">Administration</p>
        </div>
        <nav>
          <a routerLink="/admin" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">Dashboard</a>
          <a routerLink="/admin/categories" routerLinkActive="active">Categories</a>
          <a routerLink="/admin/products" routerLinkActive="active">Products</a>
          <a routerLink="/admin/pricing" routerLinkActive="active">Pricing</a>
          <a routerLink="/admin/banners" routerLinkActive="active">Banners</a>
          <a routerLink="/admin/orders" routerLinkActive="active">Orders</a>
          <a routerLink="/">← Storefront</a>
        </nav>
      </aside>
      <main class="admin-main" id="main">
        <router-outlet />
      </main>
    </div>
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminLayout {}