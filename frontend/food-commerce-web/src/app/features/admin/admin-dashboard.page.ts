import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { defaultDashboardPeriod } from '../../core/admin/admin-dashboard-period';
import { AdminDashboard } from '../../core/admin/admin.models';
import { AdminService } from '../../core/admin/admin.service';
import { Button } from '../../shared/ui/button';
import { ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';

@Component({
  selector: 'jp-admin-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, CurrencyPipe, DatePipe, RouterLink, Button, Field, Input, Skeleton, ErrorState],
  template: `
    <header>
      <p class="jp-eyebrow">Overview</p>
      <h1 class="jp-h1">Dashboard</h1>
    </header>

    <form class="admin-toolbar admin-toolbar--open dashboard-filters" [formGroup]="rangeForm" (ngSubmit)="applyRange()">
      <jp-field label="From">
        <input jpInput type="date" formControlName="from" data-testid="admin-dashboard-from" />
      </jp-field>
      <jp-field label="To">
        <input jpInput type="date" formControlName="to" data-testid="admin-dashboard-to" />
      </jp-field>
      <button jpButton type="submit" [loading]="loading()" data-testid="admin-dashboard-apply">Apply</button>
    </form>

    @if (loading() && !data()) {
      <jp-skeleton width="100%" height="200px" />
    } @else if (error()) {
      <jp-error-state heading="Could not load dashboard" (retry)="load()" />
    } @else if (data(); as d) {
      <p class="jp-small jp-muted dashboard-period">
        Orders, revenue, and customers for {{ d.periodFrom | date: 'mediumDate' }} – {{ d.periodTo | date: 'mediumDate' }}.
        Product count and low stock are current snapshots.
      </p>
      <dl class="admin-stat-grid" data-testid="admin-dashboard">
        <div class="admin-stat"><dt>Orders</dt><dd>{{ d.totalOrders }}</dd></div>
        <div class="admin-stat"><dt>Revenue</dt><dd>{{ d.totalRevenueInr | currency: 'INR' : 'symbol' : '1.0-0' }}</dd></div>
        <div class="admin-stat"><dt>Customers</dt><dd>{{ d.totalCustomers }}</dd></div>
        <div class="admin-stat"><dt>Products</dt><dd>{{ d.totalProducts }}</dd></div>
        <div class="admin-stat"><dt>Pending orders</dt><dd>{{ d.pendingOrders }}</dd></div>
        <div class="admin-stat"><dt>Low stock SKUs</dt><dd>{{ d.lowStockVariantCount }}</dd></div>
      </dl>

      @if (d.recentOrders.length) {
        <h2 class="jp-h2">Recent orders</h2>
        <table class="admin-table">
          <thead>
            <tr><th>Order</th><th>Status</th><th>Payment</th><th>Total</th><th>Placed</th></tr>
          </thead>
          <tbody>
            @for (o of d.recentOrders; track o.id) {
              <tr>
                <td><a [routerLink]="['/admin/orders', o.id]">{{ o.orderNumber }}</a></td>
                <td>{{ o.status }}</td>
                <td>{{ o.paymentStatus }}</td>
                <td>{{ o.grandTotal | currency: 'INR' : 'symbol' : '1.0-0' }}</td>
                <td>{{ o.placedAtUtc | date: 'short' }}</td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (d.bestsellers.length) {
        <h2 class="jp-h2">Top sellers</h2>
        <table class="admin-table">
          <thead>
            <tr><th>Product</th><th>Units sold</th></tr>
          </thead>
          <tbody>
            @for (b of d.bestsellers; track b.productId) {
              <tr>
                <td><a [routerLink]="['/admin/products', b.productId]">{{ b.name }}</a></td>
                <td>{{ b.unitsSold }}</td>
              </tr>
            }
          </tbody>
        </table>
      }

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
  styles: `
    .dashboard-filters {
      margin-bottom: var(--jp-space-6);
    }

    .dashboard-period {
      margin: 0 0 var(--jp-space-6);
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminDashboardPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly fb = inject(FormBuilder);

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly data = signal<AdminDashboard | null>(null);

  readonly rangeForm = this.fb.nonNullable.group({
    from: ['', Validators.required],
    to: ['', Validators.required],
  });

  ngOnInit(): void {
    const defaults = defaultDashboardPeriod();
    this.rangeForm.setValue(defaults);
    this.load();
  }

  applyRange(): void {
    if (this.rangeForm.invalid) {
      return;
    }
    this.load();
  }

  load(): void {
    const { from, to } = this.rangeForm.getRawValue();
    this.loading.set(true);
    this.error.set(false);
    this.admin.getDashboard(from, to).subscribe({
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