import { isPlatformBrowser } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnInit,
  PLATFORM_ID,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../core/auth/auth.service';
import { CartService } from '../core/cart/cart.service';
import { CatalogService } from '../core/catalog/catalog.service';
import { CommerceRealtimeService } from '../core/realtime/commerce-realtime.service';
import { MobileNavItem, NavItem } from './nav-items';
import { SiteFooter } from './site-footer';
import { Button } from '../shared/ui/button';
import { Logo } from '../shared/ui/brand';
import { Skeleton } from '../shared/ui/feedback';
import { Icon } from '../shared/ui/icon';

@Component({
  selector: 'jp-site-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Logo, Button, Skeleton, Icon, FormsModule, NavItem, MobileNavItem, SiteFooter],
  template: `
    <a class="jp-skip-link" href="#main">Skip to content</a>
    <header class="header">
      <div class="jp-container header__inner">
        <div class="header__start">
          <button
            type="button"
            class="header__menu-btn"
            (click)="openDrawer()"
            aria-label="Open menu"
            data-testid="mobile-menu-open"
            [attr.aria-expanded]="drawerOpen()"
            aria-controls="mobile-nav"
          >
            <jp-icon name="menu" [size]="22" />
          </button>
          <a routerLink="/" class="header__brand" aria-label="Jaadi Pickles home" (click)="closeDrawer()"><jp-logo /></a>
        </div>

        <nav class="header__nav" aria-label="Primary">
          <a class="header__nav-link" routerLink="/" routerLinkActive="header__nav-link--active" [routerLinkActiveOptions]="{ exact: true }">Home</a>
          <a class="header__nav-link" routerLink="/shop" routerLinkActive="header__nav-link--active">Shop</a>
          @switch (catalog.navigationLoadStatus()) {
            @case ('ready') {
              @for (item of catalog.navigation(); track item.id) {
                <jp-nav-item class="header__nav-item" [item]="item" (navigate)="closeDrawer()" />
              }
            }
            @case ('loading') {
              <jp-skeleton width="72px" height="20px" />
              <jp-skeleton width="88px" height="20px" />
            }
          }
          <a class="header__nav-link" routerLink="/about" routerLinkActive="header__nav-link--active">About us</a>
          <a class="header__nav-link" routerLink="/contact" routerLinkActive="header__nav-link--active">Contact</a>
        </nav>

        <form class="header__search" role="search" (submit)="submitSearch($event)">
          <label class="jp-visually-hidden" for="header-search">Search products</label>
          <jp-icon name="search" [size]="18" />
          <input
            id="header-search"
            class="header__search-input"
            name="q"
            type="search"
            autocomplete="off"
            placeholder="Search pickles, podis..."
            [(ngModel)]="searchQuery"
          />
        </form>

        <div class="header__actions" aria-label="Account and bag">
          <button type="button" class="header__icon-btn" disabled aria-disabled="true" aria-label="Wishlist (coming soon)">
            <jp-icon name="heart" [size]="20" />
          </button>
          <a routerLink="/cart" class="header__icon-btn" aria-label="View bag" data-testid="header-cart">
            <jp-icon name="bag" [size]="20" />
            @if (cart.itemCount() > 0) {
              <span class="header__badge">{{ cart.itemCount() }}</span>
            }
          </a>
          @switch (auth.status()) {
            @case ('unknown') {
              <jp-skeleton width="112px" height="40px" radius="999px" />
            }
            @case ('authenticated') {
              <a routerLink="/account" class="header__account" aria-label="My account">
                <span class="header__avatar"><jp-icon name="user" [size]="18" /></span>
                <span class="header__name">{{ auth.firstName() }}</span>
              </a>
            }
            @default {
              <a jpButton variant="ghost" size="sm" routerLink="/auth/login" [queryParams]="returnParams()">Sign in</a>
              <a jpButton size="sm" routerLink="/auth/signup" class="header__signup">Create account</a>
            }
          }
        </div>
      </div>
    </header>

    @if (drawerOpen()) {
      <button type="button" class="drawer-backdrop" aria-label="Close menu" (click)="closeDrawer()"></button>
    }
    <nav
      id="mobile-nav"
      class="drawer"
      [class.drawer--open]="drawerOpen()"
      aria-label="Mobile menu"
      [attr.aria-hidden]="!drawerOpen()"
      data-testid="mobile-nav"
    >
      <div class="drawer__head">
        <jp-logo />
        <button type="button" class="header__icon-btn" (click)="closeDrawer()" aria-label="Close menu">
          <jp-icon name="x" [size]="22" />
        </button>
      </div>
      <form class="drawer__search" role="search" (submit)="submitSearch($event)">
        <label class="jp-visually-hidden" for="drawer-search">Search products</label>
        <input id="drawer-search" class="jp-input" name="q" type="search" placeholder="Search products" [(ngModel)]="searchQuery" />
        <button jpButton size="sm" type="submit">Search</button>
      </form>
      <div class="drawer__links">
        <a routerLink="/" (click)="closeDrawer()">Home</a>
        <a routerLink="/shop" (click)="closeDrawer()">Shop</a>
        @for (item of catalog.navigation(); track item.id) {
          <jp-mobile-nav-item [item]="item" (navigate)="closeDrawer()" />
        }
        <a routerLink="/about" (click)="closeDrawer()">About us</a>
        <a routerLink="/contact" (click)="closeDrawer()">Contact</a>
      </div>
    </nav>

    <main id="main" class="main" tabindex="-1">
      <router-outlet />
    </main>
    <jp-site-footer />
  `,
  styleUrl: './site-shell.scss',
})
export class SiteShell implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly catalog = inject(CatalogService);
  protected readonly cart = inject(CartService);
  private readonly realtime = inject(CommerceRealtimeService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  protected readonly drawerOpen = signal(false);
  protected searchQuery = '';

  ngOnInit(): void {
    if (this.isBrowser) {
      this.catalog.ensureNavigationLoaded();
      this.realtime.start();
      void this.cart.ensureLoaded();
      void this.auth.ensureInitialized().then(() => {
        if (this.auth.isAuthenticated()) {
          void this.cart.mergeGuestAfterLogin();
        }
      });
    }
    if (!this.isBrowser) {
      return;
    }
    const sub = this.router.events.pipe(filter((e) => e instanceof NavigationEnd)).subscribe(() => this.closeDrawer());
    this.destroyRef.onDestroy(() => sub.unsubscribe());
  }

  protected returnParams(): Record<string, string> {
    const url = this.router.url;
    return url && url !== '/' && !url.startsWith('/auth') ? { returnUrl: url } : {};
  }

  protected openDrawer(): void {
    this.drawerOpen.set(true);
    document.body.style.overflow = 'hidden';
  }

  protected closeDrawer(): void {
    this.drawerOpen.set(false);
    if (this.isBrowser) {
      document.body.style.overflow = '';
    }
  }

  protected submitSearch(event: Event): void {
    event.preventDefault();
    const q = this.searchQuery.trim();
    this.closeDrawer();
    void this.router.navigate(['/shop'], q ? { queryParams: { q } } : {});
  }
}