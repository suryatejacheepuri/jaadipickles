import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { SeoService } from '../../core/seo/seo.service';
import { Button } from '../../shared/ui/button';
import { Icon } from '../../shared/ui/icon';

/**
 * Phase 1 landing page. The full storefront home (hero carousel, categories, bestsellers ...)
 * is Phase 2 and will be driven entirely by admin-managed content.
 */
@Component({
  selector: 'jp-home-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, Icon],
  template: `
    <section class="welcome">
      <div class="jp-container welcome__inner">
        <p class="jp-eyebrow">Pickles &middot; Podis &middot; Snacks</p>
        @if (auth.isAuthenticated()) {
          <h1 class="jp-display">Welcome back, {{ auth.firstName() }}.</h1>
        } @else {
          <h1 class="jp-display">Traditional flavours, made in small batches.</h1>
        }
        <p class="jp-lead welcome__lead">
          Our storefront is being prepared. Create an account now and you'll be ready when the shelves open.
        </p>
        <div class="welcome__actions">
          @if (auth.isAuthenticated()) {
            <a jpButton size="lg" routerLink="/account">My account <jp-icon name="arrow-right" [size]="18" /></a>
          } @else {
            <a jpButton size="lg" routerLink="/auth/signup">Create an account</a>
            <a jpButton size="lg" variant="secondary" routerLink="/auth/login">Sign in</a>
          }
        </div>
      </div>
    </section>
  `,
  styles: `
    .welcome {
      border-bottom: 1px solid var(--jp-color-border);
      background-color: var(--jp-color-bg-subtle);
      background-image: radial-gradient(rgb(29 26 22 / 5%) 1px, transparent 1.1px);
      background-size: 20px 20px;
    }
    .welcome__inner {
      display: grid;
      gap: var(--jp-space-5);
      padding-block: clamp(3rem, 2rem + 6vw, 7rem);
      max-width: 860px;
      margin-inline: auto;
      text-align: center;
      justify-items: center;
    }
    .welcome__lead {
      max-width: 52ch;
    }
    .welcome__actions {
      display: flex;
      flex-wrap: wrap;
      justify-content: center;
      gap: var(--jp-space-3);
      margin-top: var(--jp-space-2);
    }
  `,
})
export class HomePage {
  protected readonly auth = inject(AuthService);

  constructor() {
    inject(SeoService).setPage({
      title: 'Jaadi Pickles',
      description: 'Homemade pickles, podis and traditional snacks from Jaadi Pickles.',
    });
  }
}
