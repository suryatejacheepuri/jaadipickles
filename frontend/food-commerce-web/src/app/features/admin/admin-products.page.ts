import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminProductListItem } from '../../core/admin/admin.models';
import { AdminService } from '../../core/admin/admin.service';
import { ErrorState, Skeleton } from '../../shared/ui/feedback';

@Component({
  selector: 'jp-admin-products',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, CurrencyPipe, Skeleton, ErrorState],
  template: `
    <h1 class="jp-h1">Products</h1>
    @if (loading()) {
      <jp-skeleton height="320px" width="100%" />
    } @else if (error()) {
      <jp-error-state heading="Could not load products" (retry)="load()" />
    } @else {
      <table class="admin-table" data-testid="admin-products">
        <thead><tr><th>Name</th><th>Category</th><th>Status</th><th>Price</th><th>Stock</th><th></th></tr></thead>
        <tbody>
          @for (p of items(); track p.id) {
            <tr>
              <td>{{ p.name }}</td>
              <td>{{ p.categoryName }}</td>
              <td>{{ p.status }}</td>
              <td>{{ p.defaultPrice | currency: 'INR' }}</td>
              <td>{{ p.inStock ? 'In stock' : 'Out' }}</td>
              <td><a [routerLink]="['/admin/pricing']" [queryParams]="{ productId: p.id }">Pricing</a></td>
            </tr>
          }
        </tbody>
      </table>
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminProductsPage implements OnInit {
  private readonly admin = inject(AdminService);
  readonly loading = signal(true);
  readonly error = signal(false);
  readonly items = signal<readonly AdminProductListItem[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.admin.listProducts().subscribe({
      next: (list) => {
        this.items.set(list);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(true);
        this.loading.set(false);
      },
    });
  }
}