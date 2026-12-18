import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CheckoutService } from '../../core/checkout/checkout.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';

@Component({
  selector: 'jp-checkout-complete-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, Alert, ErrorState, Skeleton],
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
          <h1 class="jp-h1">Thank you</h1>
          <p>Order <strong data-testid="complete-order-number">{{ orderNumber() }}</strong> is confirmed. Full order history arrives in the next release.</p>
        </section>
        @if (summary(); as order) {
          <dl class="complete__meta">
            <div><dt>Total paid</dt><dd data-testid="complete-grand-total">{{ format(order.totals.grandTotal) }}</dd></div>
            <div><dt>Deliver to</dt><dd>{{ order.shippingAddress.fullName }}, {{ order.shippingAddress.city }}</dd></div>
          </dl>
          <ul class="complete__lines">
            @for (line of order.lines; track line.sku) {
              <li>{{ line.quantity }}× {{ line.productName }} ({{ line.variantName }})</li>
            }
          </ul>
        }
        <a jpButton routerLink="/shop">Continue shopping</a>
      }
    </div>
  `,
  styles: `
    .complete__hero {
      margin: var(--jp-space-8) 0;
    }
    .complete__meta {
      display: grid;
      gap: var(--jp-space-3);
      margin-bottom: var(--jp-space-6);
    }
    .complete__lines {
      list-style: none;
      padding: 0;
      margin: 0 0 var(--jp-space-8);
      font-size: var(--jp-text-sm);
      color: var(--jp-color-text-muted);
    }
  `,
})
export class CheckoutCompletePage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly checkout = inject(CheckoutService);

  readonly orderId = signal('');
  readonly orderNumber = signal('');
  readonly paid = signal(false);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly summary = signal<import('../../core/checkout/checkout.models').CheckoutOrderSummary | null>(null);

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('orderId');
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

  format(amount: number): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(amount);
  }
}