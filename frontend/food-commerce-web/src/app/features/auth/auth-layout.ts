import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { Logo } from '../../shared/ui/brand';

/**
 * Split-screen layout for authentication. Desktop shows an editorial brand panel beside the form;
 * phones get a compact brand band so the form starts above the fold.
 */
@Component({
  selector: 'jp-auth-layout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, Logo],
  template: `
    <div class="auth">
      <aside class="auth__brand" aria-label="About Jaadi Pickles">
        <div class="auth__brand-inner">
          <a routerLink="/" class="auth__brand-logo" aria-label="Jaadi Pickles home"
            ><jp-logo inverse
          /></a>
          <div class="auth__story">
            <p class="auth__eyebrow">Pickles &middot; Podis &middot; Snacks</p>
            <p class="auth__headline">Traditional flavours, <em>made in small batches.</em></p>
            <p class="auth__copy">
              Sign in to save favourites, check out faster and follow every order from our kitchen
              to your door.
            </p>
          </div>
          <svg class="auth__art" viewBox="0 0 320 260" aria-hidden="true" focusable="false">
            <g fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round">
              <rect x="58" y="44" width="76" height="18" rx="4" />
              <path d="M50 66h92l8 16v120a14 14 0 0 1-14 14H56a14 14 0 0 1-14-14V82z" />
              <path d="M50 120c14-9 28 9 42 0s28-9 50 0" class="auth__art-accent" />
              <rect x="184" y="96" width="58" height="14" rx="3.5" />
              <path d="M178 114h70l6 12v76a11 11 0 0 1-11 11h-60a11 11 0 0 1-11-11v-76z" />
              <path d="M178 150c11-7 22 7 33 0s22-7 43 0" class="auth__art-accent" />
            </g>
            <g class="auth__art-dots">
              <circle cx="74" cy="160" r="4" />
              <circle cx="96" cy="176" r="3" />
              <circle cx="114" cy="152" r="3.5" />
              <circle cx="88" cy="196" r="2.5" />
              <circle cx="206" cy="178" r="3" />
              <circle cx="224" cy="192" r="2.5" />
            </g>
            <path d="M20 232h280" stroke="currentColor" stroke-width="1" opacity="0.4" />
          </svg>
        </div>
      </aside>
      <div class="auth__main">
        <header class="auth__mobile-bar">
          <a routerLink="/" aria-label="Jaadi Pickles home"><jp-logo /></a>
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
