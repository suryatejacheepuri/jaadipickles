import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminDashboard } from '../../core/admin/admin.models';
import { AdminService } from '../../core/admin/admin.service';
import { ErrorState, Skeleton } from '../../shared/ui/feedback';

@Component({
  selector: 'jp-admin-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DatePipe, RouterLink, Skeleton, ErrorState],
  template: `
    <header>
      <p class="jp-eyebrow">Overview</p>
      <h1 class="jp-h1">Dashboard</h1>
    </header>
    @if (loading()) {
      <jp-skeleton width="100%" height="200px" />
    } @else if (error()) {
      <jp-error-state heading="Could not load dashboard" (retry)="load()" />
    } @else if (data(); as d) {
      <dl class="admin-stat-grid" data-testid="admin-dashboard">
        <div class="admin-stat"><dt>Orders</dt><dd>{{ d.totalOrders }}</dd></div>
        <div class="admin-stat"><dt>Revenue</dt><dd>{{ d.totalRevenueInr | currency: 'INR' : 'symbol' : '1.0-0' }}</dd></div>
        <div class="admin-stat"><dt>Customers</dt><dd>{{ d.totalCustomers }}</dd></div>
        <div class="admin-stat"><dt>Products</dt><dd>{{ d.totalProducts }}</dd></div>
        <div class="admin-stat"><dt>Pending orders</dt><dd>{{ d.pendingOrders }}</dd></div>
        <div class="admin-stat"><dt>Low stock SKUs</dt><dd>{{ d.lowStockVariantCount }}</dd></div>
      </dl>
      @if (d.lowStockVariants.length) {
        <h2 class="jp-h2">Low stock</h2>
        <table class="admin-table">
          <thead>
            <tr><th>Product</th><th>SKU</th><th>Available</th></tr>
          </thead>
          <tbody>
            @for (v of d.lowStockVariants; track v.variantId) {
              <tr>
                <td>{{ v.productName }} — {{ v.variantName }}</td>
                <td>{{ v.sku }}</td>
                <td>{{ v.quantityAvailable }}</td>
              </tr>
            }
          </tbody>
        </table>
      }
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminDashboardPage implements OnInit {
  private readonly admin = inject(AdminService);
  readonly loading = signal(true);
  readonly error = signal(false);
  readonly data = signal<AdminDashboard | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(false);
    this.admin.getDashboard().subscribe({
      next: (d) => {
        this.data.set(d);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(true);
        this.loading.set(false);
      },
    });
  }
}