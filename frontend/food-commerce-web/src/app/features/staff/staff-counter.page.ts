import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import {
  StaffCartLine,
  StaffCatalogProduct,
  StaffCatalogVariant,
  StaffCounterService,
} from '../../core/staff/staff-counter.service';
import { toApiProblem } from '../../core/api/api';
import { sortVariantsByPackSize } from '../../core/catalog/sort-variants';
import { Button } from '../../shared/ui/button';
import { Alert, ErrorState } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { ToastService } from '../../shared/ui/toast';
import { controlError, indianMobile } from '../../shared/validation/validators';

type PaymentChoice = 'Cash' | 'Upi' | 'Mixed';

@Component({
  selector: 'jp-staff-counter-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, CurrencyPipe, Button, Field, Input, Alert, ErrorState],
  template: `
    <div class="counter" data-testid="staff-counter">
      <header class="counter__head">
        <div>
          <p class="jp-eyebrow">Offline stall</p>
          <h1>Counter</h1>
          <p class="jp-small jp-muted">Signed in as {{ staffName() }}</p>
        </div>
        <button jpButton type="button" variant="ghost" (click)="signOut()">Sign out</button>
      </header>

      @if (catalogError()) {
        <jp-error-state heading="Could not load products" (retry)="loadCatalog()" />
      } @else {
        <div class="counter__grid">
          <section>
            <input
              class="counter__search"
              type="search"
              placeholder="Search products or SKU"
              [value]="search()"
              (input)="onSearch($event)"
            />
            <ul class="counter__products">
              @for (p of filteredProducts(); track p.productId) {
                <li>
                  <p class="counter__product-name">{{ p.name }}</p>
                  <div class="counter__variants">
                    @for (v of packVariants(p.variants); track v.variantId) {
                      <button
                        type="button"
                        class="counter__variant"
                        [disabled]="!v.inStock"
                        (click)="addVariant(p, v)"
                      >
                        {{ v.name }} · {{ v.unitPrice | currency: 'INR' }}
                        @if (v.trackInventory) {
                          <span class="jp-small">({{ v.quantityOnHand }} left)</span>
                        }
                      </button>
                    }
                  </div>
                </li>
              }
            </ul>
          </section>

          <section class="counter__sale">
            <h2 class="jp-h3">Current sale</h2>
            @if (!cart().length) {
              <p class="jp-muted">Tap a size to add items.</p>
            } @else {
              <ul class="counter__cart">
                @for (line of cart(); track line.variantId) {
                  <li>
                    <div>
                      <strong>{{ line.productName }}</strong>
                      <span class="jp-small jp-muted">{{ line.variantName }}</span>
                    </div>
                    <div class="counter__qty">
                      <button type="button" aria-label="Decrease" (click)="changeQty(line.variantId, -1)">−</button>
                      <span>{{ line.quantity }}</span>
                      <button type="button" aria-label="Increase" (click)="changeQty(line.variantId, 1)">+</button>
                    </div>
                    <span>{{ line.unitPrice * line.quantity | currency: 'INR' }}</span>
                  </li>
                }
              </ul>
              <p class="counter__total">Total <strong>{{ cartTotal() | currency: 'INR' }}</strong></p>
            }

            <form class="counter__checkout" [formGroup]="checkout" (ngSubmit)="completeSale()" novalidate>
              @if (saleProblem()) {
                <jp-alert tone="danger">{{ saleProblem() }}</jp-alert>
              }
              <jp-field label="Customer mobile" [error]="checkoutError('customerMobile', 'Mobile')">
                <input
                  jpInput
                  formControlName="customerMobile"
                  inputmode="tel"
                  autocomplete="tel"
                  (blur)="lookupCustomerByMobile()"
                  (input)="customerLookup.set(null)"
                />
              </jp-field>
              @if (customerLookup(); as found) {
                <jp-alert tone="info">
                  Found <strong>{{ found.fullName }}</strong> for this number. Confirm the name below or edit it.
                </jp-alert>
              }
              <jp-field label="Customer name" [error]="checkoutError('customerName', 'Name')">
                <input jpInput formControlName="customerName" autocomplete="name" />
              </jp-field>

              <fieldset class="counter__pay-mode">
                <legend>Payment</legend>
                <label><input type="radio" formControlName="paymentMode" value="Cash" /> Cash</label>
                <label><input type="radio" formControlName="paymentMode" value="Upi" /> UPI</label>
                <label><input type="radio" formControlName="paymentMode" value="Mixed" /> Cash + UPI</label>
              </fieldset>

              @if (checkout.controls.paymentMode.value === 'Mixed') {
                <jp-field label="Cash amount" [error]="checkoutError('cashAmount', 'Cash')">
                  <input jpInput type="number" formControlName="cashAmount" min="0" step="0.01" />
                </jp-field>
                <jp-field label="UPI amount" [error]="checkoutError('upiAmount', 'UPI')">
                  <input jpInput type="number" formControlName="upiAmount" min="0" step="0.01" />
                </jp-field>
              }

              <jp-field label="Note (optional)">
                <input jpInput formControlName="note" />
              </jp-field>

              <button jpButton type="submit" size="lg" block [loading]="saving()" [disabled]="!cart().length">
                Confirm payment &amp; complete sale
              </button>
            </form>
          </section>
        </div>
      }
    </div>
  `,
  styles: `
    .counter {
      padding: var(--space-6);
      max-width: 1200px;
      margin: 0 auto;
    }

    .counter__head {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: var(--space-4);
      margin-bottom: var(--space-6);
    }

    .counter__grid {
      display: grid;
      gap: var(--space-8);
      grid-template-columns: 1fr;
    }

    @media (min-width: 960px) {
      .counter__grid {
        grid-template-columns: 1fr 22rem;
      }
    }

    .counter__search {
      width: 100%;
      margin-bottom: var(--space-4);
      padding: var(--space-3);
    }

    .counter__products {
      list-style: none;
      padding: 0;
      margin: 0;
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
      max-height: 70vh;
      overflow: auto;
    }

    .counter__variants {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-2);
      margin-top: var(--space-2);
    }

    .counter__variant {
      border: 1px solid var(--border-subtle);
      border-radius: var(--radius-pill);
      padding: var(--space-2) var(--space-3);
      background: var(--surface-1);
      cursor: pointer;
    }

    .counter__variant:disabled {
      opacity: 0.45;
      cursor: not-allowed;
    }

    .counter__sale {
      border: 1px solid var(--border-subtle);
      border-radius: var(--radius-lg);
      padding: var(--space-5);
      align-self: start;
    }

    .counter__cart {
      list-style: none;
      padding: 0;
      margin: var(--space-4) 0;
      display: flex;
      flex-direction: column;
      gap: var(--space-3);
    }

    .counter__cart li {
      display: grid;
      grid-template-columns: 1fr auto auto;
      gap: var(--space-2);
      align-items: center;
    }

    .counter__qty {
      display: flex;
      align-items: center;
      gap: var(--space-2);
    }

    .counter__qty button {
      width: 2rem;
      height: 2rem;
    }

    .counter__total {
      display: flex;
      justify-content: space-between;
      margin-bottom: var(--space-4);
    }

    .counter__checkout {
      display: flex;
      flex-direction: column;
      gap: var(--space-3);
    }

    .counter__pay-mode {
      border: none;
      padding: 0;
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-3);
    }
  `,
})
export class StaffCounterPage implements OnInit {
  private readonly staffApi = inject(StaffCounterService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly staffName = computed(() => this.auth.user()?.fullName ?? 'Staff');
  protected readonly products = signal<readonly StaffCatalogProduct[]>([]);
  protected readonly search = signal('');
  protected readonly cart = signal<StaffCartLine[]>([]);
  protected readonly catalogError = signal(false);
  protected readonly saving = signal(false);
  protected readonly saleProblem = signal<string | null>(null);
  protected readonly checkoutSubmitted = signal(false);
  protected readonly customerLookup = signal<{ fullName: string } | null>(null);
  private lookupGeneration = 0;

  protected packVariants(variants: StaffCatalogProduct['variants']): StaffCatalogProduct['variants'] {
    return sortVariantsByPackSize(variants);
  }

  protected readonly filteredProducts = computed(() => {
    const q = this.search().trim().toLowerCase();
    if (!q) {
      return this.products();
    }

    return this.products().filter(
      (p) =>
        p.name.toLowerCase().includes(q) ||
        p.variants.some((v) => v.sku.toLowerCase().includes(q) || v.name.toLowerCase().includes(q)),
    );
  });

  protected readonly cartTotal = computed(() =>
    this.cart().reduce((sum, line) => sum + line.unitPrice * line.quantity, 0),
  );

  protected readonly checkout = this.fb.group({
    customerName: ['', [Validators.required, Validators.maxLength(100)]],
    customerMobile: ['', [Validators.required, indianMobile]],
    paymentMode: ['Cash' as PaymentChoice, [Validators.required]],
    cashAmount: [0, [Validators.min(0)]],
    upiAmount: [0, [Validators.min(0)]],
    note: ['', [Validators.maxLength(500)]],
  });

  ngOnInit(): void {
    void this.loadCatalog();
  }

  protected onSearch(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.search.set(value);
  }

  protected async lookupCustomerByMobile(): Promise<void> {
    const control = this.checkout.controls.customerMobile;
    control.markAsTouched();
    if (control.invalid) {
      return;
    }

    const gen = ++this.lookupGeneration;
    const mobile = control.value.trim();
    try {
      const hit = await this.staffApi.lookupCustomer(mobile);
      if (gen !== this.lookupGeneration) {
        return;
      }

      this.customerLookup.set({ fullName: hit.fullName });
      this.checkout.controls.customerName.setValue(hit.fullName);
      this.checkout.controls.customerName.markAsTouched();
    } catch {
      if (gen === this.lookupGeneration) {
        this.customerLookup.set(null);
      }
    }
  }

  protected async loadCatalog(): Promise<void> {
    this.catalogError.set(false);
    try {
      this.products.set(await this.staffApi.catalog());
    } catch {
      this.catalogError.set(true);
    }
  }

  protected addVariant(product: StaffCatalogProduct, variant: StaffCatalogVariant): void {
    if (!variant.inStock) {
      return;
    }

    this.cart.update((lines) => {
      const existing = lines.find((l) => l.variantId === variant.variantId);
      if (existing) {
        return lines.map((l) =>
          l.variantId === variant.variantId ? { ...l, quantity: l.quantity + 1 } : l,
        );
      }

      return [
        ...lines,
        {
          variantId: variant.variantId,
          productName: product.name,
          variantName: variant.name,
          unitPrice: variant.unitPrice,
          quantity: 1,
        },
      ];
    });
  }

  protected changeQty(variantId: string, delta: number): void {
    this.cart.update((lines) =>
      lines
        .map((l) => (l.variantId === variantId ? { ...l, quantity: l.quantity + delta } : l))
        .filter((l) => l.quantity > 0),
    );
  }

  protected checkoutError(name: keyof typeof this.checkout.controls, label: string): string | null {
    return controlError(this.checkout.controls[name], label, this.checkoutSubmitted());
  }

  protected async completeSale(): Promise<void> {
    this.checkoutSubmitted.set(true);
    this.saleProblem.set(null);
    if (!this.cart().length || this.checkout.invalid) {
      this.checkout.markAllAsTouched();
      return;
    }

    const raw = this.checkout.getRawValue();
    const mode = raw.paymentMode;
    const total = this.cartTotal();
    const paymentMode = mode === 'Cash' ? 1 : mode === 'Upi' ? 2 : 3;
    let cash: number | null = null;
    let upi: number | null = null;
    if (mode === 'Cash') {
      cash = total;
    } else if (mode === 'Upi') {
      upi = total;
    } else {
      cash = raw.cashAmount;
      upi = raw.upiAmount;
    }

    this.saving.set(true);
    try {
      const result = await this.staffApi.recordSale({
        idempotencyKey: crypto.randomUUID(),
        customerName: raw.customerName.trim(),
        customerMobile: raw.customerMobile.trim(),
        lines: this.cart().map((l) => ({ variantId: l.variantId, quantity: l.quantity })),
        paymentMode,
        cashAmount: cash,
        upiAmount: upi,
        note: raw.note.trim() || null,
      });
      this.toast.show(`Sale ${result.orderNumber} recorded.`);
      this.cart.set([]);
      this.checkout.reset({
        customerName: '',
        customerMobile: '',
        paymentMode: 'Cash',
        cashAmount: 0,
        upiAmount: 0,
        note: '',
      });
      this.customerLookup.set(null);
      this.checkoutSubmitted.set(false);
      void this.loadCatalog();
    } catch (err) {
      this.saleProblem.set(toApiProblem(err).title);
    } finally {
      this.saving.set(false);
    }
  }

  protected signOut(): void {
    this.auth.logout().subscribe(() => void this.router.navigate(['/staff/login']));
  }
}