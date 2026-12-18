import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CheckoutService } from '../../core/checkout/checkout.service';
import { SeoService } from '../../core/seo/seo.service';
import { toApiProblem } from '../../core/api/api';
import { Button } from '../../shared/ui/button';
import { Alert, Skeleton } from '../../shared/ui/feedback';

@Component({
  selector: 'jp-checkout-payment-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Button, Alert, Skeleton],
  template: `
    <div class="jp-container payment-pending">
      <h1 class="jp-h1">Complete payment</h1>
      @if (loading()) {
        <jp-skeleton width="100%" height="200px" />
      } @else {
        <p class="jp-lead">Order <strong data-testid="payment-order-number">{{ orderNumber() }}</strong></p>
        @if (message()) {
          <jp-alert tone="warning" [heading]="message()!" />
        }
        <div class="payment-pending__actions" data-testid="payment-retry-panel">
          <button jpButton type="button" data-testid="payment-retry" [disabled]="busy()" (click)="retry()">
            {{ busy() ? 'Opening…' : 'Retry payment' }}
          </button>
          @if (simulated()) {
            <button jpButton variant="secondary" type="button" data-testid="payment-simulated-complete" [disabled]="busy()" (click)="simulatePay()">
              Complete test payment
            </button>
          }
          <a jpButton variant="ghost" routerLink="/shop">Continue shopping</a>
        </div>
      }
    </div>
  `,
  styles: `
    .payment-pending__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--jp-space-4);
      margin-top: var(--jp-space-8);
    }
  `,
})
export class CheckoutPaymentPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly checkout = inject(CheckoutService);
  private readonly seo = inject(SeoService);

  readonly orderId = signal('');
  readonly orderNumber = signal('');
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly message = signal<string | null>(null);
  readonly simulated = signal(false);

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('orderId');
    if (!id) {
      void this.router.navigate(['/checkout']);
      return;
    }

    this.seo.setPage({ title: 'Complete payment', noindex: true });
    this.orderId.set(id);
    void this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const status = await this.checkout.paymentStatus(this.orderId());
      this.orderNumber.set(status.orderNumber);
      if (status.paid) {
        await this.router.navigate(['/checkout/complete', this.orderId()]);
        return;
      }

      this.message.set(status.canRetry ? 'Your payment did not complete. You can try again.' : null);
    } finally {
      this.loading.set(false);
    }
  }

  async retry(): Promise<void> {
    this.busy.set(true);
    this.message.set(null);
    try {
      const session = await this.checkout.retryPayment(this.orderId());
      this.simulated.set(session.checkoutMode === 'Simulated');
      if (session.checkoutMode === 'Simulated') {
        await this.simulatePay();
        return;
      }

      const result = await this.checkout.openRazorpayCheckout(session);
      await this.checkout.verifyPayment(this.orderId(), result.paymentId, result.orderId, result.signature);
      await this.router.navigate(['/checkout/complete', this.orderId()]);
    } catch (e) {
      this.message.set(e instanceof Error ? e.message : toApiProblem(e).title);
    } finally {
      this.busy.set(false);
    }
  }

  async simulatePay(): Promise<void> {
    this.busy.set(true);
    try {
      const status = await this.checkout.completeSimulatedPayment(this.orderId());
      if (status.paid) {
        await this.router.navigate(['/checkout/complete', this.orderId()]);
      }
    } catch (e) {
      this.message.set(toApiProblem(e).title);
    } finally {
      this.busy.set(false);
    }
  }
}