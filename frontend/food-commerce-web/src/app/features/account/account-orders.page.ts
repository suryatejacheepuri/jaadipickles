import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { OrderListItem } from '../../core/orders/orders.models';
import { OrdersService } from '../../core/orders/orders.service';
import { SeoService } from '../../core/seo/seo.service';
import { Button } from '../../shared/ui/button';
import { ErrorState, Skeleton } from '../../shared/ui/feedback';
import { formatOrderStatus, orderStatusTone } from '../orders/order-status';

@Component({
  selector: 'jp-account-orders-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, CurrencyPipe, DatePipe, Button, Skeleton, ErrorState],
  template: `
    <div class="jp-container orders" data-testid="my-orders">
      <header class="orders__head">
        <p class="jp-eyebrow">My account</p>
        <h1 class="jp-h1">My orders</h1>
        <p class="jp-lead">Payment, delivery and refund status for every order you have placed.</p>
      </header>

      @if (loading()) {
        <jp-skeleton width="100%" height="240px" />
      } @else if (error()) {
        <jp-error-state heading="Could not load orders" (retry)="load()" />
      } @else if (!items().length) {
        <p class="jp-muted">You have not placed any orders yet.</p>
        <a jpButton routerLink="/shop">Start shopping</a>
      } @else {
        <ul class="orders__list">
          @for (o of items(); track o.orderId) {
            <li>
              <a class="orders__card" [routerLink]="['/account/orders', o.orderId]">
                <div class="orders__card-top">
                  <span class="orders__number">{{ o.orderNumber }}</span>
                  <span class="orders__badge" [attr.data-tone]="tone(o.status)">{{ format(o.status) }}</span>
                </div>
                <p class="orders__meta">
                  {{ o.itemCount }} item{{ o.itemCount === 1 ? '' : 's' }} ·
                  {{ o.grandTotal | currency: 'INR' }} ·
                  Placed {{ o.placedAtUtc | date: 'mediumDate' }}
                </p>
                <p class="orders__payment jp-small jp-muted">Payment: {{ format(o.paymentStatus) }}</p>
                @if (o.estimatedDeliveryDate) {
                  <p class="orders__eta jp-small">Est. delivery {{ o.estimatedDeliveryDate | date: 'mediumDate' }}</p>
                }
              </a>
            </li>
          }
        </ul>
      }
    </div>
  `,
  styles: `
    .orders__head {
      margin-block: var(--jp-space-8) var(--jp-space-6);
    }
    .orders__list {
      list-style: none;
      padding: 0;
      margin: 0;
      display: grid;
      gap: var(--jp-space-4);
    }
    .orders__card {
      display: block;
      padding: var(--jp-space-5);
      border-radius: var(--jp-radius-md);
      border: 1px solid var(--jp-color-border);
      background: var(--jp-color-surface);
      text-decoration: none;
      color: inherit;
      transition: border-color var(--jp-duration-fast);
    }
    .orders__card:hover {
      border-color: var(--jp-color-accent);
    }
    .orders__card-top {
      display: flex;
      flex-wrap: wrap;
      gap: var(--jp-space-3);
      align-items: center;
      justify-content: space-between;
    }
    .orders__number {
      font-family: var(--jp-font-display);
      font-size: var(--jp-text-lg);
    }
    .orders__badge {
      font-size: var(--jp-text-xs);
      text-transform: uppercase;
      letter-spacing: 0.04em;
      padding: 0.2rem 0.5rem;
      border-radius: var(--jp-radius-full);
      background: var(--jp-color-bg-subtle);
    }
    .orders__badge[data-tone='success'] {
      color: var(--jp-color-success);
    }
    .orders__badge[data-tone='warning'] {
      color: var(--jp-color-warning);
    }
    .orders__badge[data-tone='danger'] {
      color: var(--jp-color-danger);
    }
    .orders__meta {
      margin: var(--jp-space-2) 0 0;
    }
  `,
})
export class AccountOrdersPage implements OnInit {
  private readonly orders = inject(OrdersService);
  private readonly seo = inject(SeoService);

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly items = signal<readonly OrderListItem[]>([]);
  readonly format = formatOrderStatus;
  readonly tone = orderStatusTone;

  ngOnInit(): void {
    this.seo.setPage({ title: 'My orders', noindex: true });
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(false);
    try {
      const page = await this.orders.listMyOrders({ pageSize: 50 });
      this.items.set(page.items);
    } catch {
      this.error.set(true);
    } finally {
      this.loading.set(false);
    }
  }
}