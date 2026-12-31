import { isPlatformBrowser } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  OnInit,
  PLATFORM_ID,
  signal,
} from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';
import { SeoService } from '../../core/seo/seo.service';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Logo } from '../../shared/ui/brand';
import { Icon } from '../../shared/ui/icon';

@Component({
  selector: 'jp-admin-layout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Logo, Icon],
  template: `
    <div class="admin-shell" data-testid="admin-shell">
      <header class="admin-topbar" aria-label="Admin navigation">
        <button
          type="button"
          class="admin-topbar__menu"
          (click)="openDrawer()"
          aria-label="Open admin menu"
          data-testid="admin-menu-open"
          [attr.aria-expanded]="drawerOpen()"
          aria-controls="admin-mobile-nav"
        >
          <jp-icon name="menu" [size]="20" />
        </button>
        <jp-logo class="admin-topbar__logo" />
        <p class="jp-small jp-muted admin-topbar__label">{{ auth.canManageStaff() ? 'Admin' : 'Operations' }}</p>
      </header>

      @if (drawerOpen()) {
        <button type="button" class="admin-drawer-backdrop" aria-label="Close menu" (click)="closeDrawer()"></button>
      }

      <aside
        id="admin-mobile-nav"
        class="admin-nav"
        [class.admin-nav--open]="drawerOpen()"
        aria-label="Administration"
      >
        <div class="admin-nav__head">
          <div class="admin-nav__brand">
            <jp-logo />
            <p class="jp-small jp-muted">{{ auth.canManageStaff() ? 'Administration' : 'Operations' }}</p>
          </div>
          <button type="button" class="admin-nav__close" (click)="closeDrawer()" aria-label="Close menu">
            <jp-icon name="x" [size]="22" />
          </button>
        </div>
        <nav aria-label="Administration">
          <a routerLink="/admin" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }" (click)="closeDrawer()">Dashboard</a>
          <a routerLink="/admin/categories" routerLinkActive="active" (click)="closeDrawer()">Categories</a>
          <a routerLink="/admin/products" routerLinkActive="active" (click)="closeDrawer()">Products</a>
          <a routerLink="/admin/pricing" routerLinkActive="active" (click)="closeDrawer()">Pricing</a>
          <a routerLink="/admin/banners" routerLinkActive="active" (click)="closeDrawer()">Banners</a>
          <a routerLink="/admin/orders" routerLinkActive="active" (click)="closeDrawer()">Orders</a>
          @if (auth.canManageStaff()) {
            <a routerLink="/admin/staff" routerLinkActive="active" (click)="closeDrawer()">Staff</a>
          }
          <a routerLink="/staff/counter" routerLinkActive="active" (click)="closeDrawer()">Counter</a>
          <a routerLink="/" (click)="closeDrawer()">← Storefront</a>
        </nav>
      </aside>
      <main class="admin-main" id="main">
        <router-outlet />
      </main>
    </div>
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminLayout implements OnInit {
  private readonly seo = inject(SeoService);
  protected readonly auth = inject(AuthService);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  protected readonly drawerOpen = signal(false);

  ngOnInit(): void {
    this.seo.setPage({ title: 'Administration', noindex: true });
  }

  protected openDrawer(): void {
    this.drawerOpen.set(true);
    if (this.isBrowser) {
      document.body.style.overflow = 'hidden';
    }
  }

  protected closeDrawer(): void {
    this.drawerOpen.set(false);
    if (this.isBrowser) {
      document.body.style.overflow = '';
    }
  }
}