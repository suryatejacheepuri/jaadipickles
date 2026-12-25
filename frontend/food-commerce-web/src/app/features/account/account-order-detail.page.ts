import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { OrderDetail } from '../../core/orders/orders.models';
import { OrdersService } from '../../core/orders/orders.service';
import { SeoService } from '../../core/seo/seo.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field } from '../../shared/ui/field';
import { formatOrderStatus, orderStatusTone } from '../orders/order-status';

@Component({
  selector: 'jp-account-order-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, CurrencyPipe, DatePipe, Button, Skeleton, ErrorState, Alert, Field],
  template: `
    <div class="jp-container order-detail" data-testid="order-detail">
      @if (loading()) {
        <jp-skeleton width="100%" height="360px" />
      } @else if (error()) {
        <jp-error-state heading="Order not found" description="This order may belong to another account." (retry)="load()" />
      } @else if (order(); as o) {
        <p class="jp-eyebrow"><a routerLink="/account/orders">← My orders</a></p>
        <header class="order-detail__head">
          <h1 class="jp-h1">{{ o.summary.orderNumber }}</h1>
          <span class="order-detail__badge" [attr.data-tone]="tone(o.summary.status)">{{ format(o.summary.status) }}</span>
        </header>

        <dl class="order-detail__grid">
          <div><dt>Payment</dt><dd data-testid="order-payment-status">{{ format(o.summary.paymentStatus) }}</dd></div>
          <div><dt>Placed</dt><dd>{{ o.summary.placedAtUtc | date: 'medium' }}</dd></div>
          @if (o.summary.estimatedDeliveryDate) {
            <div><dt>Estimated delivery</dt><dd data-testid="order-eta">{{ o.summary.estimatedDeliveryDate | date: 'mediumDate' }}</dd></div>
          }
          @if (o.summary.trackingNumber) {
            <div>
              <dt>Tracking</dt>
              <dd data-testid="order-tracking">
                @if (o.summary.trackingUrl) {
                  <a [href]="o.summary.trackingUrl" target="_blank" rel="noopener noreferrer">
                    {{ o.summary.carrier }} {{ o.summary.trackingNumber }}
                  </a>
                } @else {
                  {{ o.summary.carrier }} {{ o.summary.trackingNumber }}
                }
              </dd>
            </div>
          }
        </dl>

        @if (o.summary.status === 'Cancelled') {
          <jp-alert tone="warning" heading="Order cancelled">
            {{ o.summary.cancellationReason || 'This order was cancelled.' }}
          </jp-alert>
        }

        @if (o.refunds.length) {
          <section class="order-detail__section">
            <h2 class="jp-h3">Refunds</h2>
            <ul>
              @for (r of o.refunds; track r.id) {
                <li>{{ r.amount | currency: 'INR' }} — {{ format(r.status) }} ({{ r.reason }})</li>
              }
            </ul>
          </section>
        }

        <section class="order-detail__section">
          <h2 class="jp-h3">Items</h2>
          <ul class="order-detail__lines">
            @for (line of o.summary.lines; track line.sku) {
              <li>
                <span>{{ line.quantity }}× {{ line.productName }} ({{ line.variantName }})</span>
                <span>{{ line.lineTotal | currency: 'INR' }}</span>
              </li>
            }
          </ul>
          <p class="order-detail__total">Total {{ o.summary.totals.grandTotal | currency: 'INR' }}</p>
        </section>

        <section class="order-detail__section">
          <h2 class="jp-h3">Delivery address</h2>
          <p>
            {{ o.summary.shippingAddress.fullName }} · {{ o.summary.shippingAddress.mobileNumber }}<br />
            {{ o.summary.shippingAddress.line1 }}, {{ o.summary.shippingAddress.city }},
            {{ o.summary.shippingAddress.state }} {{ o.summary.shippingAddress.postalCode }}
          </p>
        </section>

        @if (o.timeline.length) {
          <section class="order-detail__section">
            <h2 class="jp-h3">Updates</h2>
            <ol class="order-detail__timeline">
              @for (e of o.timeline; track e.changedAtUtc + e.toStatus) {
                <li>
                  <strong>{{ format(e.toStatus) }}</strong>
                  <span class="jp-small jp-muted">{{ e.changedAtUtc | date: 'medium' }}</span>
                  @if (e.note) {
                    <span>{{ e.note }}</span>
                  }
                </li>
              }
            </ol>
          </section>
        }

        @if (o.canCancel) {
          <jp-field label="Cancel this order">
            <textarea
              rows="2"
              [value]="cancelReason()"
              (input)="cancelReason.set(($any($event.target)).value)"
              placeholder="Tell us why you are cancelling"
            ></textarea>
          </jp-field>
          <button jpButton variant="secondary" type="button" [loading]="cancelling()" (click)="cancel()">Cancel order</button>
        }

        <div class="order-detail__actions">
          <a jpButton routerLink="/shop">Continue shopping</a>
        </div>
      }
    </div>
  `,
  styles: `
    .order-detail__head {
      display: flex;
      flex-wrap: wrap;
      gap: var(--jp-space-4);
      align-items: center;
      margin-bottom: var(--jp-space-6);
    }
    .order-detail__badge {
      font-size: var(--jp-text-xs);
      text-transform: uppercase;
      letter-spacing: 0.04em;
      padding: 0.25rem 0.6rem;
      border-radius: var(--jp-radius-full);
      background: var(--jp-color-bg-subtle);
    }
    .order-detail__grid {
      display: grid;
      gap: var(--jp-space-3);
      margin-bottom: var(--jp-space-8);
    }
    .order-detail__section {
      margin-bottom: var(--jp-space-8);
    }
    .order-detail__lines {
      list-style: none;
      padding: 0;
      margin: 0;
    }
    .order-detail__lines li {
      display: flex;
      justify-content: space-between;
      gap: var(--jp-space-4);
      padding-block: var(--jp-space-2);
      border-bottom: 1px solid var(--jp-color-border);
    }
    .order-detail__total {
      text-align: right;
      font-family: var(--jp-font-display);
      margin-top: var(--jp-space-4);
    }
    .order-detail__timeline {
      margin: 0;
      padding-left: var(--jp-space-5);
      display: grid;
      gap: var(--jp-space-3);
    }
    .order-detail__actions {
      margin-top: var(--jp-space-8);
    }
  `,
})
export class AccountOrderDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly orders = inject(OrdersService);
  private readonly seo = inject(SeoService);

  readonly orderId = signal('');
  readonly order = signal<OrderDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal(false);
  readonly cancelling = signal(false);
  readonly cancelReason = signal('Changed my mind');
  readonly format = formatOrderStatus;
  readonly tone = orderStatusTone;

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('orderId');
    if (id) {
      this.orderId.set(id);
      this.seo.setPage({ title: 'Order details', noindex: true });
      void this.load();
    }
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(false);
    try {
      this.order.set(await this.orders.getMyOrder(this.orderId()));
    } catch {
      this.error.set(true);
    } finally {
      this.loading.set(false);
    }
  }

  async cancel(): Promise<void> {
    this.cancelling.set(true);
    try {
      this.order.set(await this.orders.cancelMyOrder(this.orderId(), this.cancelReason()));
    } finally {
      this.cancelling.set(false);
    }
  }
}