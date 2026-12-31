import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AdminOrderDetail } from '../../core/orders/orders.models';
import { OrdersService } from '../../core/orders/orders.service';
import { AuthService } from '../../core/auth/auth.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { formatOrderStatus } from '../orders/order-status';

@Component({
  selector: 'jp-admin-order-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, FormsModule, CurrencyPipe, Button, Skeleton, ErrorState, Alert, Field, Input],
  template: `
    <div data-testid="admin-order-detail">
      @if (loading()) {
        <jp-skeleton width="100%" height="400px" />
      } @else if (error()) {
        <jp-error-state heading="Could not load order" (retry)="load()" />
      } @else if (detail(); as d) {
        <p class="jp-eyebrow"><a routerLink="/admin/orders">← Orders</a></p>
        <h1 class="jp-h1">{{ d.order.summary.orderNumber }}</h1>
        <p class="jp-lead">{{ d.customerName }} · {{ d.customerEmail }} · {{ d.customerMobile }}</p>

        @if (canWriteOrders()) {
        <section class="admin-order__panel">
          <h2 class="jp-h3">Fulfilment</h2>
          <form class="admin-order__form" (submit)="$event.preventDefault(); saveFulfilment()">
            <jp-field label="Order status">
              <select jpInput [ngModel]="fulfilStatus()" (ngModelChange)="fulfilStatus.set($event)" name="status">
                @for (s of fulfilmentStatuses; track s) {
                  <option [value]="s">{{ format(s) }}</option>
                }
              </select>
            </jp-field>
            <jp-field label="Carrier">
              <input jpInput type="text" [ngModel]="carrier()" (ngModelChange)="carrier.set($event)" name="carrier" />
            </jp-field>
            <jp-field label="Tracking number">
              <input
                jpInput
                type="text"
                [ngModel]="trackingNumber()"
                (ngModelChange)="trackingNumber.set($event)"
                name="tracking"
                data-testid="admin-tracking-number"
              />
            </jp-field>
            <jp-field label="Tracking URL">
              <input jpInput type="url" [ngModel]="trackingUrl()" (ngModelChange)="trackingUrl.set($event)" name="url" />
            </jp-field>
            <jp-field label="Note (optional)">
              <input jpInput type="text" [ngModel]="note()" (ngModelChange)="note.set($event)" name="note" />
            </jp-field>
            <button jpButton type="submit" [loading]="saving()">Save fulfilment</button>
          </form>
        </section>

        <section class="admin-order__panel">
          <h2 class="jp-h3">Cancel or refund</h2>
          @if (d.order.summary.paymentStatus === 'Paid' || d.order.summary.paymentStatus === 'PartiallyRefunded') {
            <form class="admin-order__form" (submit)="$event.preventDefault(); refund()">
              <jp-field label="Refund amount (INR)">
                <input
                  jpInput
                  type="number"
                  step="0.01"
                  [ngModel]="refundAmount()"
                  (ngModelChange)="refundAmount.set(+$event)"
                  name="amount"
                />
              </jp-field>
              <jp-field label="Refund reason">
                <input jpInput type="text" [ngModel]="refundReason()" (ngModelChange)="refundReason.set($event)" name="reason" />
              </jp-field>
              <button jpButton variant="secondary" type="submit" [loading]="refunding()">Issue refund</button>
            </form>
          }
          <jp-field label="Cancellation reason">
            <input jpInput type="text" [ngModel]="cancelReason()" (ngModelChange)="cancelReason.set($event)" name="cancel" />
          </jp-field>
          <button jpButton variant="ghost" type="button" [loading]="cancelling()" (click)="cancel()">Cancel order</button>
        </section>
        }

        <section class="admin-order__panel">
          <h2 class="jp-h3">Lines</h2>
          <ul>
            @for (line of d.order.summary.lines; track line.sku) {
              <li>{{ line.quantity }}× {{ line.productName }} — {{ line.lineTotal | currency: 'INR' }}</li>
            }
          </ul>
          <p><strong>Total:</strong> {{ d.order.summary.totals.grandTotal | currency: 'INR' }}</p>
          <p><strong>Payment:</strong> {{ format(d.order.summary.paymentStatus) }}</p>
          <p><strong>Fulfilment:</strong> {{ format(d.order.summary.status) }}</p>
        </section>

        @if (message()) {
          <jp-alert tone="success" [heading]="message()!" />
        }
      }
    </div>
  `,
  styles: `
    .admin-order__panel {
      margin-block: var(--jp-space-8);
      padding: var(--jp-space-6);
      border: 1px solid var(--jp-color-border);
      border-radius: var(--jp-radius-md);
      background: var(--jp-color-surface);
    }
    .admin-order__form {
      display: grid;
      gap: var(--jp-space-4);
      max-width: 28rem;
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminOrderDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly orders = inject(OrdersService);
  private readonly auth = inject(AuthService);
  readonly canWriteOrders = this.auth.canWriteOrders;

  readonly orderId = signal('');
  readonly detail = signal<AdminOrderDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal(false);
  readonly saving = signal(false);
  readonly cancelling = signal(false);
  readonly refunding = signal(false);
  readonly message = signal<string | null>(null);

  readonly fulfilStatus = signal('Confirmed');
  readonly carrier = signal('');
  readonly trackingNumber = signal('');
  readonly trackingUrl = signal('');
  readonly note = signal('');
  readonly cancelReason = signal('Customer request');
  readonly refundAmount = signal(0);
  readonly refundReason = signal('Customer request');

  readonly format = formatOrderStatus;
  readonly fulfilmentStatuses = [
    'Confirmed',
    'Processing',
    'Packed',
    'Shipped',
    'OutForDelivery',
    'Delivered',
    'Cancelled',
  ] as const;

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('orderId');
    if (id) {
      this.orderId.set(id);
      void this.load();
    }
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(false);
    try {
      const d = await this.orders.getAdminOrder(this.orderId());
      this.detail.set(d);
      this.fulfilStatus.set(d.order.summary.status);
      this.carrier.set(d.order.summary.carrier ?? '');
      this.trackingNumber.set(d.order.summary.trackingNumber ?? '');
      this.trackingUrl.set(d.order.summary.trackingUrl ?? '');
      this.refundAmount.set(d.order.summary.totals.grandTotal);
    } catch {
      this.error.set(true);
    } finally {
      this.loading.set(false);
    }
  }

  async saveFulfilment(): Promise<void> {
    const d = this.detail();
    if (!d) {
      return;
    }

    this.saving.set(true);
    this.message.set(null);
    try {
      const updated = await this.orders.updateFulfilment(this.orderId(), {
        status: this.fulfilStatus(),
        carrier: this.carrier() || undefined,
        trackingNumber: this.trackingNumber() || undefined,
        trackingUrl: this.trackingUrl() || undefined,
        note: this.note() || undefined,
        rowVersion: d.rowVersion,
      });
      this.detail.set(updated);
      this.message.set('Fulfilment updated.');
    } finally {
      this.saving.set(false);
    }
  }

  async cancel(): Promise<void> {
    this.cancelling.set(true);
    try {
      this.detail.set(await this.orders.cancelAdminOrder(this.orderId(), this.cancelReason()));
      this.message.set('Order cancelled.');
    } finally {
      this.cancelling.set(false);
    }
  }

  async refund(): Promise<void> {
    this.refunding.set(true);
    try {
      await this.orders.refundOrder(this.orderId(), {
        amount: this.refundAmount(),
        reason: this.refundReason(),
        idempotencyKey: crypto.randomUUID().replace(/-/g, ''),
      });
      await this.load();
      this.message.set('Refund processed.');
    } finally {
      this.refunding.set(false);
    }
  }
}