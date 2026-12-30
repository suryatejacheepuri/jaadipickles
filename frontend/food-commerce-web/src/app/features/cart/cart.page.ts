import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartService } from '../../core/cart/cart.service';
import { SeoService } from '../../core/seo/seo.service';
import { CartLine } from '../../core/cart/cart.models';
import { Button } from '../../shared/ui/button';
import { Alert, EmptyState, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { CatalogImage, CATALOG_IMAGE_FALLBACK } from '../../shared/ui/catalog-image';
import { toApiProblem } from '../../core/api/api';
import { ToastService } from '../../shared/ui/toast';

@Component({
  selector: 'jp-cart-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, CatalogImage, Alert, EmptyState, ErrorState, Skeleton],
  template: `
    <div class="jp-container cart-page">
      <h1 class="jp-h1">Your bag</h1>
      @switch (cartService.status()) {
        @case ('loading') {
          <jp-skeleton width="100%" height="240px" />
        }
        @case ('error') {
          <jp-error-state heading="Could not load your bag" (retry)="reload()" />
        }
        @default {
          @if (!lines().length) {
            <jp-empty-state heading="Your bag is empty" description="Explore our pickles, podis and snacks — add a few favourites to get started.">
              <a jpButton routerLink="/shop">Shop now</a>
            </jp-empty-state>
          } @else {
            @if (priceAlerts().length) {
              <jp-alert tone="warning" heading="Prices updated" data-testid="cart-price-alert">
                <p>{{ priceAlerts().join(' ') }}</p>
              </jp-alert>
              <p style="margin-top: var(--jp-space-4)">
                <button jpButton type="button" variant="secondary" size="sm" (click)="acceptPrices()" [disabled]="busy()">
                  Accept updated prices
                </button>
              </p>
            }
            <div class="cart-page__layout" data-testid="cart-layout">
              <ul class="cart-lines">
                @for (line of lines(); track line.id) {
                  <li class="cart-line" [attr.data-testid]="'cart-line-' + line.sku">
                    <jp-catalog-image
                      class="cart-line__img"
                      [src]="line.imageUrl ?? fallback"
                      [width]="96"
                      [height]="96"
                    />
                    <div class="cart-line__body">
                      <a class="cart-line__title" [routerLink]="['/products', line.productSlug]">{{ line.productName }}</a>
                      <p class="jp-small jp-muted">{{ line.variantName }} · {{ line.sku }}</p>
                      @if (!line.available) {
                        <jp-alert tone="warning" heading="Unavailable">Remove this item to continue.</jp-alert>
                      }
                      @if (line.priceChanged) {
                        <p class="jp-small" data-testid="cart-line-price-changed">Price updated since you added this item</p>
                      }
                      <div class="cart-line__qty">
                        <button type="button" class="qty-btn" (click)="changeQty(line, line.quantity - 1)" [disabled]="busy() || line.quantity <= 1" aria-label="Decrease quantity">−</button>
                        <span data-testid="cart-line-qty">{{ line.quantity }}</span>
                        <button type="button" class="qty-btn" (click)="changeQty(line, line.quantity + 1)" [disabled]="busy() || line.quantity >= line.maxQuantity" aria-label="Increase quantity">+</button>
                      </div>
                      <button type="button" class="cart-line__remove jp-small" (click)="remove(line)" [disabled]="busy()">Remove</button>
                    </div>
                    <p class="cart-line__price" data-testid="cart-line-total">
                      {{ format(line.lineTotal) }}
                      @if (line.compareAtPrice && line.compareAtPrice > line.unitPrice) {
                        <span class="jp-small jp-muted">{{ format(line.compareAtPrice * line.quantity) }}</span>
                      }
                    </p>
                  </li>
                }
              </ul>
              <aside class="cart-summary" data-testid="cart-summary">
                <h2 class="jp-h3">Summary</h2>
                <dl class="cart-summary__rows">
                  <div><dt>Subtotal</dt><dd data-testid="cart-subtotal">{{ format(totals().subtotal) }}</dd></div>
                  @if (totals().discountTotal > 0) {
                    <div><dt>Discounts</dt><dd>−{{ format(totals().discountTotal) }}</dd></div>
                  }
                  <div><dt>GST</dt><dd data-testid="cart-tax">{{ format(totals().taxTotal) }}</dd></div>
                  <div>
                    <dt>Delivery</dt>
                    <dd data-testid="cart-delivery">{{ totals().deliveryTotal === 0 ? 'Free' : format(totals().deliveryTotal) }}</dd>
                  </div>
                  <div class="cart-summary__total">
                    <dt>Total</dt>
                    <dd data-testid="cart-grand-total">{{ format(totals().grandTotal) }}</dd>
                  </div>
                </dl>
                <a jpButton routerLink="/checkout" data-testid="cart-checkout">Proceed to checkout</a>
                <p class="jp-small jp-muted">Prices include applicable taxes. Delivery is calculated at checkout.</p>
              </aside>
            </div>
          }
        }
      }
    </div>
  `,
  styles: `
    .cart-page__layout {
      display: grid;
      gap: var(--jp-space-8);
      margin-top: var(--jp-space-8);
    }
    @media (min-width: 900px) {
      .cart-page__layout {
        grid-template-columns: 1fr min(320px, 36vw);
        align-items: start;
      }
    }
    .cart-lines {
      list-style: none;
      padding: 0;
      margin: 0;
      display: flex;
      flex-direction: column;
      gap: var(--jp-space-6);
    }
    .cart-line {
      display: grid;
      grid-template-columns: 96px 1fr auto;
      gap: var(--jp-space-4);
      padding-bottom: var(--jp-space-6);
      border-bottom: 1px solid var(--jp-color-border-subtle);
    }
    .cart-line__img {
      width: 96px;
      height: 96px;
      border-radius: var(--jp-radius-md);
      overflow: hidden;
    }
    .cart-line__title {
      font-weight: 600;
      color: inherit;
      text-decoration: none;
    }
    .cart-line__qty {
      display: inline-flex;
      align-items: center;
      gap: var(--jp-space-3);
      margin-top: var(--jp-space-3);
    }
    .qty-btn {
      min-width: 2.75rem;
      min-height: 2.75rem;
      border-radius: var(--jp-radius-full);
      border: 1px solid var(--jp-color-border);
      background: var(--jp-color-surface);
      touch-action: manipulation;
      cursor: pointer;
    }
    .cart-line__remove {
      display: block;
      margin-top: var(--jp-space-2);
      background: none;
      border: none;
      color: var(--jp-color-text-muted);
      cursor: pointer;
      text-decoration: underline;
    }
    .cart-line__price {
      font-weight: 600;
      text-align: right;
    }
    .cart-summary {
      padding: var(--jp-space-6);
      border: 1px solid var(--jp-color-border-subtle);
      border-radius: var(--jp-radius-lg);
      background: var(--jp-color-surface-elevated);
    }
    .cart-summary__rows {
      margin: var(--jp-space-4) 0;
      display: flex;
      flex-direction: column;
      gap: var(--jp-space-3);
    }
    .cart-summary__rows > div {
      display: flex;
      justify-content: space-between;
      gap: var(--jp-space-4);
    }
    .cart-summary__total {
      font-weight: 700;
      padding-top: var(--jp-space-3);
      border-top: 1px solid var(--jp-color-border-subtle);
    }
  `,
})
export class CartPage implements OnInit {
  protected readonly fallback = CATALOG_IMAGE_FALLBACK;
  protected readonly cartService = inject(CartService);
  private readonly seo = inject(SeoService);
  private readonly toast = inject(ToastService);
  private readonly busySignal = signal(false);

  readonly busy = this.busySignal.asReadonly();
  readonly lines = computed(() => this.cartService.cart().lines);
  readonly totals = computed(() => this.cartService.cart().totals);
  readonly priceAlerts = computed(() =>
    this.cartService
      .cart()
      .issues.filter((i) => i.code === 'cart.price_changed')
      .map((i) => i.message),
  );

  ngOnInit(): void {
    this.seo.setPage({ title: 'Your bag', noindex: true });
    void this.reload();
  }

  async reload(): Promise<void> {
    await this.cartService.refresh();
  }

  format(amount: number): string {
    return new Intl.NumberFormat('en-IN', {
      style: 'currency',
      currency: this.totals().currency,
    }).format(amount);
  }

  async changeQty(line: CartLine, quantity: number): Promise<void> {
    if (quantity < 1) {
      return;
    }

    this.busySignal.set(true);
    try {
      await this.cartService.updateQuantity(line.id, quantity);
    } catch (err) {
      this.toast.error(toApiProblem(err).title);
      await this.cartService.refresh();
    } finally {
      this.busySignal.set(false);
    }
  }

  async remove(line: CartLine): Promise<void> {
    this.busySignal.set(true);
    try {
      await this.cartService.removeItem(line.id);
    } catch (err) {
      this.toast.error(toApiProblem(err).title);
      await this.cartService.refresh();
    } finally {
      this.busySignal.set(false);
    }
  }

  async acceptPrices(): Promise<void> {
    this.busySignal.set(true);
    try {
      await this.cartService.acknowledgePrices();
    } catch (err) {
      this.toast.error(toApiProblem(err).title);
    } finally {
      this.busySignal.set(false);
    }
  }
}