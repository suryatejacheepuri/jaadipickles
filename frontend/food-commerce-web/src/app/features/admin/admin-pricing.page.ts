import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { AdminProductDetail, AdminVariant, PriceHistoryEntry } from '../../core/admin/admin.models';
import { defaultVariantInventory } from '../../core/admin/default-variant-inventory';
import { AdminService } from '../../core/admin/admin.service';
import { AuthService } from '../../core/auth/auth.service';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { ToastService } from '../../shared/ui/toast';

@Component({
  selector: 'jp-admin-pricing',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Field, Input, Button, CurrencyPipe, DatePipe, Skeleton, ErrorState, Alert],
  template: `
    <section data-testid="admin-pricing">
      <h1 class="jp-h1">Pricing &amp; inventory</h1>
    @if (!productId()) {
      <jp-alert tone="info" heading="Choose a product from the Products screen to edit variant prices and inventory." />
    } @else if (loading()) {
      <jp-skeleton height="280px" width="100%" />
    } @else if (error()) {
      <jp-error-state heading="Could not load product" (retry)="load()" />
    } @else if (product(); as p) {
      <p class="jp-lead">{{ p.name }}</p>
      <div class="admin-table-wrap">
        @for (v of p.variants; track v.id) {
          <section style="margin-block: var(--jp-space-8); padding-bottom: var(--jp-space-8); border-bottom: 1px solid var(--jp-color-border)">
            <h2 class="jp-h3">{{ v.name }} <span class="jp-small jp-muted">({{ v.sku }})</span></h2>
            <p class="jp-small">Version {{ v.priceVersion }} · effective {{ v.discountPrice ?? v.sellingPrice | currency: 'INR' }}</p>
            <form [formGroup]="priceForm(v.id)" (ngSubmit)="save(v)">
              <div style="display: grid; gap: var(--jp-space-4); max-width: 28rem">
                <jp-field label="Base (MRP)"><input jpInput type="number" formControlName="basePrice" /></jp-field>
                <jp-field label="Selling"><input jpInput type="number" formControlName="sellingPrice" /></jp-field>
                <jp-field label="Discount (optional)"><input jpInput type="number" formControlName="discountPrice" /></jp-field>
                <jp-field label="Reason"><input jpInput formControlName="reason" /></jp-field>
              </div>
              @if (canWriteCatalog()) {
              <button jpButton type="submit" [loading]="savingId() === v.id" style="margin-top: var(--jp-space-4)">Save prices</button>
              }
            </form>
            <form class="admin-inventory-form" [formGroup]="inventoryForm(v.id)" (ngSubmit)="saveInventory(v)" data-testid="admin-inventory">
              <h3 class="jp-h3">Inventory</h3>
              <p class="jp-small jp-muted">Set on-hand quantity and whether checkout should block when stock is zero.</p>
              <div style="display: grid; gap: var(--jp-space-4); max-width: 28rem">
                <jp-field label="On hand"><input jpInput type="number" min="0" formControlName="quantityOnHand" [readOnly]="!canWriteCatalog()" /></jp-field>
                <jp-field label="Low-stock threshold"><input jpInput type="number" min="0" formControlName="lowStockThreshold" /></jp-field>
                <label class="jp-small"><input type="checkbox" formControlName="trackInventory" [disabled]="!canWriteCatalog()" /> Track inventory</label>
                <jp-field label="Reason (optional)"><input jpInput formControlName="reason" /></jp-field>
              </div>
              @if (canWriteCatalog()) {
              <button jpButton type="submit" variant="secondary" [loading]="inventorySavingId() === v.id" style="margin-top: var(--jp-space-4)">
                Save inventory
              </button>
              }
            </form>
            @if (history(v.id); as rows) {
              @if (rows.length) {
                <h3 class="jp-h3" style="margin-top: var(--jp-space-6)">Price history</h3>
                <table class="admin-table">
                  <thead><tr><th>When</th><th>Old</th><th>New</th><th>Version</th><th>Reason</th></tr></thead>
                  <tbody>
                    @for (h of rows; track h.id) {
                      <tr>
                        <td>{{ h.changedAtUtc | date: 'medium' }}</td>
                        <td>{{ h.oldSellingPrice | currency: 'INR' }}</td>
                        <td>{{ h.newSellingPrice | currency: 'INR' }}</td>
                        <td>{{ h.priceVersion }}</td>
                        <td>{{ h.reason ?? '—' }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              }
            }
          </section>
        }
      </div>
    }
    </section>
  `,
  styleUrl: './admin-layout.scss',
})
export class AdminPricingPage implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly auth = inject(AuthService);
  readonly canWriteCatalog = this.auth.canWriteCatalog;
  private readonly route = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly productId = signal<string | null>(null);
  readonly loading = signal(false);
  readonly error = signal(false);
  readonly product = signal<AdminProductDetail | null>(null);
  readonly savingId = signal<string | null>(null);
  readonly inventorySavingId = signal<string | null>(null);
  readonly histories = signal<Record<string, readonly PriceHistoryEntry[]>>({});

  private readonly forms = new Map<string, FormGroup>();
  private readonly inventoryForms = new Map<string, FormGroup>();

  ngOnInit(): void {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const id = params.get('productId');
      this.productId.set(id);
      if (id) {
        this.load();
      }
    });
  }

  load(): void {
    const id = this.productId();
    if (!id) {
      return;
    }
    this.loading.set(true);
    this.error.set(false);
    this.admin.getProduct(id).subscribe({
      next: (p) => {
        this.forms.clear();
        this.inventoryForms.clear();
        this.product.set(p);
        for (const v of p.variants) {
          this.buildPriceForm(v);
          this.buildInventoryForm(v);
          this.loadHistory(v.id);
        }
        this.loading.set(false);
        this.cdr.markForCheck();
      },
      error: () => {
        this.error.set(true);
        this.loading.set(false);
        this.cdr.markForCheck();
      },
    });
  }

  priceForm(variantId: string): FormGroup {
    const form = this.forms.get(variantId);
    if (!form) {
      throw new Error('Price form not ready');
    }
    return form;
  }

  inventoryForm(variantId: string): FormGroup {
    const form = this.inventoryForms.get(variantId);
    if (!form) {
      throw new Error('Inventory form not ready');
    }
    return form;
  }

  history(variantId: string): readonly PriceHistoryEntry[] {
    return this.histories()[variantId] ?? [];
  }

  save(v: AdminVariant): void {
    const form = this.forms.get(v.id);
    if (!form?.valid) {
      return;
    }
    const raw = form.getRawValue();
    this.savingId.set(v.id);
    this.admin
      .updateVariantPrice(v.id, {
        basePrice: Number(raw['basePrice']),
        sellingPrice: Number(raw['sellingPrice']),
        discountPrice: raw['discountPrice'] === '' || raw['discountPrice'] == null ? null : Number(raw['discountPrice']),
        reason: raw['reason'] || null,
        rowVersion: v.rowVersion,
      })
      .subscribe({
        next: () => {
          this.toast.success('Prices updated');
          this.savingId.set(null);
          this.load();
        },
        error: (err) => {
          this.toast.error(err?.error?.title ?? 'Update failed');
          this.savingId.set(null);
        },
      });
  }

  saveInventory(v: AdminVariant): void {
    const form = this.inventoryForms.get(v.id);
    if (!form?.valid) {
      this.toast.error('Check inventory values and try again.');
      return;
    }
    const raw = form.getRawValue();
    const inv = defaultVariantInventory(v.inventory);
    this.inventorySavingId.set(v.id);
    this.admin
      .adjustInventory(v.id, {
        quantityOnHand: Number(raw['quantityOnHand']),
        lowStockThreshold: Number(raw['lowStockThreshold']),
        trackInventory: !!raw['trackInventory'],
        reason: raw['reason'] || undefined,
        rowVersion: inv.rowVersion,
      })
      .subscribe({
        next: () => {
          this.toast.success('Inventory updated');
          this.inventorySavingId.set(null);
          this.load();
        },
        error: (err) => {
          this.toast.error(err?.error?.title ?? 'Inventory update failed');
          this.inventorySavingId.set(null);
        },
      });
  }

  private buildPriceForm(v: AdminVariant): FormGroup {
    const form = this.fb.group({
      basePrice: [v.basePrice, [Validators.required, Validators.min(0)]],
      sellingPrice: [v.sellingPrice, [Validators.required, Validators.min(0)]],
      discountPrice: [v.discountPrice ?? ''],
      reason: [''],
    });
    form.enable();
    this.forms.set(v.id, form);
    return form;
  }

  private buildInventoryForm(v: AdminVariant): FormGroup {
    const inv = defaultVariantInventory(v.inventory);
    const form = this.fb.group({
      quantityOnHand: [inv.quantityOnHand, [Validators.required, Validators.min(0)]],
      lowStockThreshold: [inv.lowStockThreshold, [Validators.required, Validators.min(0)]],
      trackInventory: [inv.trackInventory],
      reason: [''],
    });
    form.enable();
    this.inventoryForms.set(v.id, form);
    return form;
  }

  private loadHistory(variantId: string): void {
    this.admin.getPriceHistory(variantId).subscribe({
      next: (rows) => this.histories.update((m) => ({ ...m, [variantId]: rows })),
    });
  }
}