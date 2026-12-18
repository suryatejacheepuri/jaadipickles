import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminCategoryListItem, AdminProductListItem } from '../../core/admin/admin.models';
import { AdminService } from '../../core/admin/admin.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { ToastService } from '../../shared/ui/toast';

@Component({
  selector: 'jp-admin-products',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, ReactiveFormsModule, CurrencyPipe, Field, Input, Button, Skeleton, ErrorState, Alert],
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
              <td>
                <a [routerLink]="['/admin/products', p.id]" data-testid="admin-product-manage">Manage</a>
                ·
                <a [routerLink]="['/admin/pricing']" [queryParams]="{ productId: p.id }">Pricing</a>
              </td>
            </tr>
          }
        </tbody>
      </table>

      <h2 class="jp-h2" style="margin-top: var(--jp-space-10)">Add draft product</h2>
      <form [formGroup]="createForm" (ngSubmit)="create()" data-testid="admin-product-create">
        <jp-field label="Name"><input jpInput formControlName="name" /></jp-field>
        <jp-field label="Category">
          <select jpInput formControlName="categoryId">
            @for (c of categories(); track c.id) {
              <option [value]="c.id">{{ c.name }}</option>
            }
          </select>
        </jp-field>
        <jp-field label="Default SKU"><input jpInput formControlName="sku" /></jp-field>
        <jp-field label="Selling price (INR)"><input jpInput type="number" formControlName="sellingPrice" /></jp-field>
        @if (createError()) {
          <jp-alert tone="danger" [heading]="createError()!" />
        }
        <button jpButton type="submit" [loading]="creating()">Create draft</button>
      </form>
    }
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminProductsPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly creating = signal(false);
  readonly createError = signal<string | null>(null);
  readonly items = signal<readonly AdminProductListItem[]>([]);
  readonly categories = signal<readonly AdminCategoryListItem[]>([]);

  readonly createForm = this.fb.nonNullable.group({
    name: ['', Validators.required],
    categoryId: ['', Validators.required],
    sku: ['', Validators.required],
    sellingPrice: [199, [Validators.required, Validators.min(0)]],
  });

  ngOnInit(): void {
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

  create(): void {
    if (this.createForm.invalid) {
      return;
    }
    const v = this.createForm.getRawValue();
    const price = Number(v.sellingPrice);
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
        variants: [
          {
            sku: v.sku.trim().toUpperCase(),
            name: 'Default',
            basePrice: price,
            sellingPrice: price,
            discountPrice: null,
            isDefault: true,
            isActive: true,
            displayOrder: 0,
          },
        ],
        images: [],
        attributes: [],
      })
      .subscribe({
        next: () => {
          this.toast.success('Draft product created');
          this.createForm.reset({ sellingPrice: 199, categoryId: this.categories()[0]?.id ?? '' });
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