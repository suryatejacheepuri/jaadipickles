import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { Button } from '../shared/ui/button';
import { Logo } from '../shared/ui/brand';
import { Skeleton } from '../shared/ui/feedback';
import { Icon } from '../shared/ui/icon';

/**
 * Storefront chrome. Phase 1 ships the brand bar and account entry points only; the category
 * navigation (loaded from the database), search, wishlist and cart arrive in Phases 2 and 4.
 */
@Component({
  selector: 'jp-site-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, Logo, Button, Skeleton, Icon],
  template: `
    <header class="header">
      <div class="jp-container header__inner">
        <a routerLink="/" class="header__brand" aria-label="Jaadi Pickles home"><jp-logo /></a>
        <nav class="header__actions" aria-label="Account">
          @switch (auth.status()) {
            @case ('unknown') {
              <jp-skeleton width="112px" height="40px" radius="999px" />
            }
            @case ('authenticated') {
              <a routerLink="/account" class="header__account">
                <span class="header__avatar"><jp-icon name="user" [size]="18" /></span>
                <span class="header__name">{{ auth.firstName() }}</span>
              </a>
            }
            @default {
              <a jpButton variant="ghost" size="sm" routerLink="/auth/login" [queryParams]="returnParams()">Sign in</a>
              <a jpButton size="sm" routerLink="/auth/signup" class="header__signup">Create account</a>
            }
          }
        </nav>
      </div>
    </header>
    <main id="main" class="main" tabindex="-1">
      <router-outlet />
    </main>
    <footer class="footer">
      <div class="jp-container footer__inner">
        <jp-logo inverse />
        <p class="footer__copy">&copy; {{ year }} Jaadi Pickles. All rights reserved.</p>
      </div>
    </footer>
  `,
  styleUrl: './site-shell.scss',
})
export class SiteShell {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly year = new Date().getFullYear();

  protected returnParams() {
    const url = this.router.url;
    return url && url !== '/' && !url.startsWith('/auth') ? { returnUrl: url } : {};
  }
}
