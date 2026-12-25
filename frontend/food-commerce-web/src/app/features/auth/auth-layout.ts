import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { Logo } from '../../shared/ui/brand';

/** Authentication layout with editorial photography from tablet (768px) up. */
@Component({
  selector: 'jp-auth-layout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, Logo],
  template: `
    <div class="auth">
      <aside class="auth__brand" aria-label="About Jaadi Pickles">
        <div class="auth__brand-photo" aria-hidden="true">
          <picture>
            <source media="(min-width: 1024px)" srcset="/images/brand/kitchen-jars-1600.jpg" />
            <source media="(min-width: 768px)" srcset="/images/brand/kitchen-jars-1200.jpg" />
            <img
              src="/images/brand/kitchen-jars-800.jpg"
              alt=""
              width="800"
              height="1067"
              loading="eager"
              fetchpriority="high"
              decoding="async"
            />
          </picture>
          <div class="auth__brand-scrim"></div>
        </div>
        <div class="auth__brand-inner">
          <a routerLink="/" class="auth__brand-logo" aria-label="Jaadi Pickles home"><jp-logo inverse /></a>
          <div class="auth__story">
            <p class="auth__eyebrow">Pickles &middot; Podis &middot; Snacks</p>
            <p class="auth__headline">Traditional flavours, <em>made in small batches.</em></p>
            <p class="auth__copy">
              Sign in to save favourites, check out faster and follow every order from our kitchen to your door.
            </p>
          </div>
        </div>
      </aside>
      <div class="auth__main">
        <header class="auth__mobile-hero">
          <div class="auth__mobile-photo" aria-hidden="true">
            <img
              src="/images/brand/kitchen-jars-800.jpg"
              alt=""
              width="800"
              height="280"
              loading="eager"
              decoding="async"
            />
            <div class="auth__mobile-scrim"></div>
          </div>
          <a routerLink="/" class="auth__mobile-logo" aria-label="Jaadi Pickles home"><jp-logo inverse /></a>
        </header>
        <main id="main" class="auth__content" tabindex="-1">
          <router-outlet />
        </main>
      </div>
    </div>
  `,
  styleUrl: './auth-layout.scss',
})
export class AuthLayout {}