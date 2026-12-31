import { CurrencyPipe, isPlatformBrowser } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, PLATFORM_ID, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminCategoryListItem, AdminProductListItem } from '../../core/admin/admin.models';
import { AdminService } from '../../core/admin/admin.service';
import { AuthService } from '../../core/auth/auth.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { ToastService } from '../../shared/ui/toast';
import { downloadBlob } from '../../shared/download/blob-download';
import { Icon } from '../../shared/ui/icon';
import { standardJarVariants } from './admin-jar-variants';

type ProductSortKey = 'name' | 'category' | 'status' | 'price' | 'stock';

@Component({
  selector: 'jp-admin-products',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, ReactiveFormsModule, CurrencyPipe, Field, Input, Button, Skeleton, ErrorState, Alert, Icon],
  template: `
    <div class="admin-page-head">
      <h1 class="jp-h1 admin-page-head__title">Products</h1>
      <button
        type="button"
        class="admin-filter-toggle"
        (click)="toggleFilters()"
        [attr.aria-expanded]="filtersOpen()"
        aria-controls="admin-products-filters"
        data-testid="admin-products-filters-toggle"
      >
        <jp-icon name="sliders" [size]="20" />
        <span class="admin-filter-toggle__label">Filters</span>
        @if (activeFilterCount() > 0) {
          <span class="admin-filter-toggle__badge" aria-label="Active filters">{{ activeFilterCount() }}</span>
        }
      </button>
    </div>
    @if (loading()) {
      <jp-skeleton height="320px" width="100%" />
    } @else if (error()) {
      <jp-error-state heading="Could not load products" (retry)="load()" />
    } @else {
      <div
        id="admin-products-filters"
        class="admin-toolbar"
        [class.admin-toolbar--open]="filtersOpen()"
        data-testid="admin-products-toolbar"
      >
        <jp-field label="Search">
          <input jpInput type="search" [value]="filterQuery()" (input)="onSearchInput($event)" placeholder="Name or category" />
        </jp-field>
        <jp-field label="Category">
          <select jpInput [value]="filterCategoryName()" (change)="onCategoryFilter($event)">
            <option value="">All categories</option>
            @for (c of categories(); track c.id) {
              <option [value]="c.name">{{ c.name }}</option>
            }
          </select>
        </jp-field>
        <jp-field label="Status">
          <select jpInput [value]="filterStatus()" (change)="onStatusFilter($event)">
            <option value="">All statuses</option>
            @for (s of statusOptions; track s) {
              <option [value]="s">{{ s }}</option>
            }
          </select>
        </jp-field>
        <button jpButton type="button" variant="ghost" (click)="clearFilters()">Clear filters</button>
        <button jpButton type="button" variant="secondary" [loading]="exporting()" (click)="downloadExcel()">
          Download Excel
        </button>
      </div>

      <table class="admin-table" data-testid="admin-products">
        <thead>
          <tr>
            <th><button type="button" class="th-sort" (click)="toggleSort('name')">Name {{ sortMark('name') }}</button></th>
            <th><button type="button" class="th-sort" (click)="toggleSort('category')">Category {{ sortMark('category') }}</button></th>
            <th><button type="button" class="th-sort" (click)="toggleSort('status')">Status {{ sortMark('status') }}</button></th>
            <th><button type="button" class="th-sort" (click)="toggleSort('price')">Price {{ sortMark('price') }}</button></th>
            <th><button type="button" class="th-sort" (click)="toggleSort('stock')">Stock {{ sortMark('stock') }}</button></th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (p of filteredItems(); track p.id) {
            <tr>
              <td>{{ p.name }}</td>
              <td>{{ p.categoryName }}</td>
              <td>{{ p.status }}</td>
              <td>{{ p.defaultPrice | currency: 'INR' }}</td>
              <td>{{ p.inStock ? 'In stock' : 'Out' }}</td>
              <td>
                <div class="admin-row-actions">
                  <a
                    class="admin-icon-btn"
                    [routerLink]="['/admin/products', p.id]"
                    data-testid="admin-product-manage"
                    [attr.aria-label]="canWriteCatalog() ? 'Edit ' + p.name : 'View ' + p.name"
                  >
                    <jp-icon name="pencil" [size]="18" />
                  </a>
                  @if (canWriteCatalog()) {
                    <button
                      type="button"
                      class="admin-icon-btn admin-icon-btn--danger"
                      data-testid="admin-product-delete"
                      [attr.aria-label]="'Delete product ' + p.name"
                      [disabled]="archivingId() === p.id"
                      (click)="archiveProduct(p)"
                    >
                      <jp-icon name="trash-2" [size]="18" />
                    </button>
                  }
                </div>
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="6">No products match the current filters.</td>
            </tr>
          }
        </tbody>
      </table>

      @if (canWriteCatalog()) {
      <h2 class="jp-h2" style="margin-top: var(--jp-space-10)">Add draft product</h2>
      <form class="admin-form" [formGroup]="createForm" (ngSubmit)="create()" data-testid="admin-product-create">
        <jp-field label="Name"><input jpInput formControlName="name" /></jp-field>
        <jp-field label="Category">
          <select jpInput formControlName="categoryId">
            @for (c of categories(); track c.id) {
              <option [value]="c.id">{{ c.name }}</option>
            }
          </select>
        </jp-field>
        <jp-field label="SKU prefix"><input jpInput formControlName="sku" /></jp-field>
        <jp-field label="Selling price (INR)"><input jpInput type="number" formControlName="sellingPrice" /></jp-field>
        <label class="jp-small admin-form__check">
          <input type="checkbox" formControlName="useJarSizes" />
          Add pack sizes (200 g, 300 g, 500 g, 1000 g)
        </label>
        @if (createError()) {
          <jp-alert tone="danger" [heading]="createError()!" />
        }
        <button jpButton type="submit" [loading]="creating()">Create draft</button>
      </form>
      }
    }
  `,
  styles: `
    .admin-form__check {
      display: flex;
      align-items: center;
      gap: var(--jp-space-2);
      min-height: 2.75rem;
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminProductsPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthService);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  readonly canWriteCatalog = this.auth.canWriteCatalog;

  /** Collapsed on narrow screens until the filter control is used; open by default on desktop admin. */
  readonly filtersOpen = signal(false);

  readonly statusOptions = ['Draft', 'Published', 'Unpublished', 'Archived'];

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly creating = signal(false);
  readonly exporting = signal(false);
  readonly archivingId = signal<string | null>(null);
  readonly createError = signal<string | null>(null);
  readonly items = signal<readonly AdminProductListItem[]>([]);
  readonly categories = signal<readonly AdminCategoryListItem[]>([]);

  readonly filterQuery = signal('');
  readonly filterCategoryName = signal('');
  readonly filterStatus = signal('');
  readonly sortKey = signal<ProductSortKey>('name');
  readonly sortDir = signal<'asc' | 'desc'>('asc');

  readonly activeFilterCount = computed(() => {
    let n = 0;
    if (this.filterQuery().trim()) {
      n++;
    }
    if (this.filterCategoryName()) {
      n++;
    }
    if (this.filterStatus()) {
      n++;
    }
    return n;
  });

  readonly filteredItems = computed(() => {
    const q = this.filterQuery().trim().toLowerCase();
    const categoryName = this.filterCategoryName();
    const status = this.filterStatus();
    let list = this.items().filter((p) => {
      if (categoryName && p.categoryName !== categoryName) {
        return false;
      }
      if (status && p.status !== status) {
        return false;
      }
      if (!q) {
        return true;
      }
      return p.name.toLowerCase().includes(q) || p.categoryName.toLowerCase().includes(q);
    });

    const dir = this.sortDir() === 'asc' ? 1 : -1;
    const key = this.sortKey();
    list = [...list].sort((a, b) => {
      switch (key) {
        case 'category':
          return a.categoryName.localeCompare(b.categoryName) * dir || a.name.localeCompare(b.name);
        case 'status':
          return a.status.localeCompare(b.status) * dir || a.name.localeCompare(b.name);
        case 'price':
          return (a.defaultPrice - b.defaultPrice) * dir || a.name.localeCompare(b.name);
        case 'stock':
          return (Number(b.inStock) - Number(a.inStock)) * dir || a.name.localeCompare(b.name);
        default:
          return a.name.localeCompare(b.name) * dir;
      }
    });

    return list;
  });

  readonly createForm = this.fb.nonNullable.group({
    name: ['', Validators.required],
    categoryId: ['', Validators.required],
    sku: ['', Validators.required],
    sellingPrice: [199, [Validators.required, Validators.min(0)]],
    useJarSizes: [true],
  });

  ngOnInit(): void {
    if (this.isBrowser && window.matchMedia('(min-width: 1024px)').matches) {
      this.filtersOpen.set(true);
    }

    this.admin.listCategories().subscribe({
      next: (list) => {
        this.categories.set(list);
        const first = list[0];
        if (first) {
          this.createForm.patchValue({ categoryId: first.id });
        }
      },
    });
    this.load();
  }

  load(): void {
    this.loading.set(true);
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

  onSearchInput(event: Event): void {
    this.filterQuery.set((event.target as HTMLInputElement).value);
  }

  onCategoryFilter(event: Event): void {
    this.filterCategoryName.set((event.target as HTMLSelectElement).value);
  }

  onStatusFilter(event: Event): void {
    this.filterStatus.set((event.target as HTMLSelectElement).value);
  }

  clearFilters(): void {
    this.filterQuery.set('');
    this.filterCategoryName.set('');
    this.filterStatus.set('');
  }

  toggleFilters(): void {
    this.filtersOpen.update((open) => !open);
  }

  downloadExcel(): void {
    this.exporting.set(true);
    this.admin.downloadProductInventoryExport().subscribe({
      next: (blob) => {
        downloadBlob(blob, `jaadi-products-inventory-${new Date().toISOString().slice(0, 10)}.csv`);
        this.exporting.set(false);
      },
      error: () => {
        this.toast.error('Could not download export');
        this.exporting.set(false);
      },
    });
  }

  toggleSort(key: ProductSortKey): void {
    if (this.sortKey() === key) {
      this.sortDir.set(this.sortDir() === 'asc' ? 'desc' : 'asc');
      return;
    }
    this.sortKey.set(key);
    this.sortDir.set('asc');
  }

  sortMark(key: ProductSortKey): string {
    if (this.sortKey() !== key) {
      return '';
    }
    return this.sortDir() === 'asc' ? '↑' : '↓';
  }

  archiveProduct(product: AdminProductListItem): void {
    if (!globalThis.confirm(`Delete (archive) product “${product.name}”? It will be hidden from the catalog.`)) {
      return;
    }

    this.archivingId.set(product.id);
    this.admin.archiveProduct(product.id).subscribe({
      next: () => {
        this.toast.success('Product deleted');
        this.archivingId.set(null);
        this.load();
      },
      error: (err) => {
        this.toast.error(err?.error?.title ?? 'Could not delete product');
        this.archivingId.set(null);
      },
    });
  }

  create(): void {
    if (this.createForm.invalid) {
      return;
    }
    const v = this.createForm.getRawValue();
    const price = Number(v.sellingPrice);
    const skuPrefix = v.sku.trim().toUpperCase();
    const variants = v.useJarSizes
      ? standardJarVariants(skuPrefix, price)
      : [
          {
            sku: skuPrefix,
            name: 'Default',
            basePrice: price,
            sellingPrice: price,
            discountPrice: null,
            isDefault: true,
            isActive: true,
            displayOrder: 0,
          },
        ];

    this.creating.set(true);
    this.createError.set(null);
    this.admin
      .createProduct({
        name: v.name.trim(),
        categoryId: v.categoryId,
        status: 'Draft',
        isFeatured: false,
        isBestseller: false,
        isNewArrival: false,
        variants,
        images: [],
        attributes: [],
      })
      .subscribe({
        next: () => {
          this.toast.success('Draft product created');
          this.createForm.reset({
            sellingPrice: 199,
            categoryId: this.categories()[0]?.id ?? '',
            useJarSizes: true,
          });
          this.creating.set(false);
          this.load();
        },
        error: (err) => {
          this.createError.set(err?.error?.title ?? 'Create failed');
          this.creating.set(false);
        },
      });
  }
}