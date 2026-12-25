import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CheckoutService } from '../../core/checkout/checkout.service';
import { SeoService } from '../../core/seo/seo.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { formatOrderStatus } from '../orders/order-status';

@Component({
  selector: 'jp-checkout-complete-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, Alert, ErrorState, Skeleton, CurrencyPipe, DatePipe],
  template: `
    <div class="jp-container complete">
      @if (loading()) {
        <jp-skeleton width="100%" height="280px" />
      } @else if (error()) {
        <jp-error-state heading="Could not confirm payment" [description]="error()!" (retry)="load()" />
      } @else if (!paid()) {
        <jp-alert tone="warning" heading="Payment pending" data-testid="payment-pending-banner">
          We have not received verified payment for this order yet. This page only updates after server confirmation.
        </jp-alert>
        <a jpButton routerLink="/checkout/payment/{{ orderId() }}">Check payment status</a>
      } @else {
        <section class="complete__hero" data-testid="checkout-success">
          <p class="jp-eyebrow">Payment confirmed</p>
          <h1 class="jp-h1">Thank you for your order</h1>
          <p class="jp-lead">
            Order <strong data-testid="complete-order-number">{{ orderNumber() }}</strong> is confirmed. We are preparing
            your pickles for dispatch.
          </p>
        </section>
        @if (summary(); as order) {
          <dl class="complete__meta">
            <div>
              <dt>Total paid</dt>
              <dd data-testid="complete-grand-total">{{ order.totals.grandTotal | currency: 'INR' }}</dd>
            </div>
            <div>
              <dt>Payment status</dt>
              <dd>{{ format(order.paymentStatus) }}</dd>
            </div>
            @if (order.estimatedDeliveryDate) {
              <div>
                <dt>Estimated delivery</dt>
                <dd data-testid="complete-eta">{{ order.estimatedDeliveryDate | date: 'mediumDate' }}</dd>
              </div>
            }
            <div>
              <dt>Deliver to</dt>
              <dd data-testid="complete-address">
                {{ order.shippingAddress.fullName }}<br />
                {{ order.shippingAddress.line1 }}, {{ order.shippingAddress.city }},
                {{ order.shippingAddress.state }} {{ order.shippingAddress.postalCode }}
              </dd>
            </div>
            @if (order.trackingNumber) {
              <div>
                <dt>Tracking</dt>
                <dd data-testid="complete-tracking">
                  @if (order.trackingUrl) {
                    <a [href]="order.trackingUrl" target="_blank" rel="noopener noreferrer">
                      {{ order.carrier }} {{ order.trackingNumber }}
                    </a>
                  } @else {
                    {{ order.carrier }} {{ order.trackingNumber }}
                  }
                </dd>
              </div>
            }
          </dl>
          <h2 class="jp-h3">Your items</h2>
          <ul class="complete__lines">
            @for (line of order.lines; track line.sku) {
              <li>
                <span>{{ line.quantity }}× {{ line.productName }} ({{ line.variantName }})</span>
                <span>{{ line.lineTotal | currency: 'INR' }}</span>
              </li>
            }
          </ul>
        }
        <div class="complete__actions">
          <a jpButton routerLink="/shop">Continue shopping</a>
          <a jpButton variant="secondary" routerLink="/account/orders" data-testid="my-orders-link">My orders</a>
        </div>
      }
    </div>
  `,
  styles: `
    .complete__hero {
      margin: var(--jp-space-8) 0;
    }
    .complete__meta {
      display: grid;
      gap: var(--jp-space-4);
      margin-bottom: var(--jp-space-8);
    }
    .complete__meta dt {
      font-size: var(--jp-text-xs);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--jp-color-text-muted);
    }
    .complete__lines {
      list-style: none;
      padding: 0;
      margin: 0 0 var(--jp-space-8);
    }
    .complete__lines li {
      display: flex;
      justify-content: space-between;
      gap: var(--jp-space-4);
      padding-block: var(--jp-space-2);
      border-bottom: 1px solid var(--jp-color-border);
      font-size: var(--jp-text-sm);
    }
    .complete__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--jp-space-4);
    }
  `,
})
export class CheckoutCompletePage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly checkout = inject(CheckoutService);
  private readonly seo = inject(SeoService);

  readonly orderId = signal('');
  readonly orderNumber = signal('');
  readonly paid = signal(false);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly summary = signal<import('../../core/checkout/checkout.models').CheckoutOrderSummary | null>(null);
  readonly format = formatOrderStatus;

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('orderId');
    this.seo.setPage({ title: 'Order confirmed', noindex: true });
    if (id) {
      this.orderId.set(id);
      void this.load();
    }
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const status = await this.checkout.paymentStatus(this.orderId());
      this.orderNumber.set(status.orderNumber);
      this.paid.set(status.paid);
      this.summary.set(status.order);
    } catch {
      this.error.set('Refresh the page or contact support if you were charged.');
    } finally {
      this.loading.set(false);
    }
  }
}