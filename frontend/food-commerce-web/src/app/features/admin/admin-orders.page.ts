import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminOrderListItem } from '../../core/orders/orders.models';
import { OrdersService } from '../../core/orders/orders.service';
import { Button } from '../../shared/ui/button';
import { ToastService } from '../../shared/ui/toast';
import { ErrorState, Skeleton } from '../../shared/ui/feedback';
import { formatOrderStatus } from '../orders/order-status';
import { downloadBlob } from '../../shared/download/blob-download';

@Component({
  selector: 'jp-admin-orders',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, FormsModule, CurrencyPipe, DatePipe, Button, Skeleton, ErrorState],
  template: `
    <header>
      <p class="jp-eyebrow">Operations</p>
      <h1 class="jp-h1">Orders</h1>
    </header>

    <form class="admin-orders__filters" (submit)="$event.preventDefault(); load()">
      <input
        type="search"
        placeholder="Search order #, name, email"
        [ngModel]="search()"
        (ngModelChange)="search.set($event)"
        name="search"
        data-testid="admin-orders-search"
      />
      <select [ngModel]="status()" (ngModelChange)="status.set($event)" name="status">
        <option value="">All statuses</option>
        @for (s of statusOptions; track s) {
          <option [value]="s">{{ format(s) }}</option>
        }
      </select>
      <select [ngModel]="paymentStatus()" (ngModelChange)="paymentStatus.set($event)" name="payment">
        <option value="">All payments</option>
        @for (s of paymentOptions; track s) {
          <option [value]="s">{{ format(s) }}</option>
        }
      </select>
      <button jpButton type="submit" data-testid="admin-orders-apply">Apply</button>
      <button jpButton type="button" variant="secondary" [loading]="exporting()" (click)="downloadExcel()">
        Download Excel
      </button>
    </form>

    @if (loading()) {
      <jp-skeleton width="100%" height="280px" />
    } @else if (error()) {
      <jp-error-state heading="Could not load orders" (retry)="load()" />
    } @else {
      <table class="admin-table" data-testid="admin-orders">
        <thead>
          <tr>
            <th>Order</th>
            <th>Customer</th>
            <th>Channel</th>
            <th>Status</th>
            <th>Payment</th>
            <th>Total</th>
            <th>Placed</th>
          </tr>
        </thead>
        <tbody>
          @for (o of items(); track o.orderId) {
            <tr>
              <td><a [routerLink]="['/admin/orders', o.orderId]">{{ o.orderNumber }}</a></td>
              <td>{{ o.customerName }}<br /><span class="jp-small jp-muted">{{ o.customerMobile }}</span></td>
              <td>
                {{ o.channel === 'OfflineCounter' ? 'Stall' : 'Online' }}
                @if (o.channel === 'OfflineCounter' && (o.offlineCashAmount != null || o.offlineUpiAmount != null)) {
                  <br /><span class="jp-small jp-muted"
                    >Cash {{ o.offlineCashAmount ?? 0 | currency: 'INR' }} · UPI {{ o.offlineUpiAmount ?? 0 | currency: 'INR' }}</span
                  >
                }
              </td>
              <td>{{ format(o.status) }}</td>
              <td>{{ format(o.paymentStatus) }}</td>
              <td>{{ o.grandTotal | currency: 'INR' }}</td>
              <td>{{ o.placedAtUtc | date: 'short' }}</td>
            </tr>
          }
        </tbody>
      </table>
    }
  `,
  styles: `
    @use '../../../styles/breakpoints' as bp;

    .admin-orders__filters {
      display: flex;
      flex-wrap: wrap;
      gap: var(--jp-space-3);
      margin-block: var(--jp-space-6);
      align-items: stretch;

      @include bp.down(md) {
        flex-direction: column;
      }
    }
    .admin-orders__filters input,
    .admin-orders__filters select {
      padding: 0.5rem 0.75rem;
      border-radius: var(--jp-radius-sm);
      border: 1px solid var(--jp-color-border);
      font: inherit;
      min-width: 12rem;
      max-width: 100%;
    }
    .admin-orders__filters button[jpButton] {
      scroll-margin-top: 5rem;
      align-self: flex-start;
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminOrdersPage implements OnInit {
  private readonly orders = inject(OrdersService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly exporting = signal(false);
  readonly error = signal(false);
  readonly items = signal<readonly AdminOrderListItem[]>([]);
  readonly search = signal('');
  readonly status = signal('');
  readonly paymentStatus = signal('');
  readonly format = formatOrderStatus;

  readonly statusOptions = [
    'PendingPayment',
    'Confirmed',
    'Processing',
    'Packed',
    'Shipped',
    'Delivered',
    'Cancelled',
    'PaymentFailed',
  ] as const;

  readonly paymentOptions = ['Pending', 'Paid', 'Failed', 'Refunded', 'PartiallyRefunded'] as const;

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(false);
    try {
      const page = await this.orders.listAdminOrders({
        search: this.search() || undefined,
        status: this.status() || undefined,
        paymentStatus: this.paymentStatus() || undefined,
        pageSize: 50,
      });
      this.items.set(page.items);
    } catch {
      this.error.set(true);
    } finally {
      this.loading.set(false);
    }
  }

  async downloadExcel(): Promise<void> {
    this.exporting.set(true);
    try {
      const blob = await this.orders.downloadAdminOrdersExport();
      downloadBlob(blob, `jaadi-orders-${new Date().toISOString().slice(0, 10)}.csv`);
    } catch {
      this.toast.error('Could not download export');
    } finally {
      this.exporting.set(false);
    }
  }
}