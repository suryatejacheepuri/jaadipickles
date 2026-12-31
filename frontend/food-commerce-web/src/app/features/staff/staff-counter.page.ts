import { CurrencyPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  HostListener,
  inject,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { sortVariantsByPackSize } from '../../core/catalog/sort-variants';
import {
  StaffCartLine,
  StaffCatalogProduct,
  StaffCatalogVariant,
  StaffCounterService,
} from '../../core/staff/staff-counter.service';
import { formatPackLabel, formatPackLabelReadable } from '../../core/staff/staff-pack-label';
import { canIncreaseCartQuantity, clampCartQuantity } from '../../core/staff/staff-cart-stock';
import { cartGrandTotal, cartSubtotal, lineGrandTotal } from '../../core/staff/staff-sale-totals';
import { toApiProblem } from '../../core/api/api';
import { Button } from '../../shared/ui/button';
import { CatalogImage } from '../../shared/ui/catalog-image';
import { Alert, ErrorState } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { Icon } from '../../shared/ui/icon';
import { ToastService } from '../../shared/ui/toast';
import { controlError, indianMobile } from '../../shared/validation/validators';

type PaymentChoice = 'Cash' | 'Upi' | 'Mixed';

@Component({
  selector: 'jp-staff-counter-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    CurrencyPipe,
    Button,
    Field,
    Input,
    Alert,
    ErrorState,
    CatalogImage,
    Icon,
  ],
  template: `
    <div class="pos" data-testid="staff-counter" [class.pos--order-open]="orderOpen()">
      <header class="pos__head">
        <div>
          <p class="jp-eyebrow">Offline stall</p>
          <h1 class="pos__title">Counter.</h1>
          <p class="jp-small jp-muted">Signed in as {{ staffName() }}</p>
        </div>
        <div class="pos__head-actions">
          <a class="pos__ops" routerLink="/admin">Dashboard</a>
          <span class="pos__badge" [class.pos__badge--ready]="!catalogError()">
            <span class="pos__badge-desk">{{ catalogError() ? 'Offline' : 'Offline ready' }}</span>
            <span class="pos__badge-mob">Offline</span>
          </span>
          <button type="button" class="pos__icon-btn" aria-label="Sign out" (click)="signOut()">
            <jp-icon name="log-out" [size]="18" />
          </button>
        </div>
      </header>

      @if (catalogError()) {
        <jp-error-state heading="Could not load products" (retry)="loadCatalog()" />
      } @else {
        <div class="pos__body">
          <section class="pos__catalog" aria-label="Products">
            <label class="pos__search">
              <jp-icon name="search" [size]="18" />
              <input
                #searchInput
                type="search"
                [value]="search()"
                (input)="onSearch($event)"
                [placeholder]="searchPlaceholder()"
                autocomplete="off"
              />
              <kbd class="pos__kbd">⌘K</kbd>
            </label>

            <div class="pos__chips" role="tablist" aria-label="Categories">
              <button
                type="button"
                class="pos__chip"
                [class.pos__chip--on]="categoryFilter() === ''"
                (click)="categoryFilter.set('')"
              >
                All
              </button>
              @for (cat of categories(); track cat) {
                <button
                  type="button"
                  class="pos__chip"
                  [class.pos__chip--on]="categoryFilter() === cat"
                  (click)="categoryFilter.set(cat)"
                >
                  {{ cat }}
                </button>
              }
            </div>

            <ul class="pos__grid">
              @for (p of filteredProducts(); track p.productId) {
                <li class="pos-card">
                  <header class="pos-card__head">
                    <jp-catalog-image
                      class="pos-card__img"
                      [src]="p.imageUrl ?? ''"
                      [alt]="p.name"
                      [width]="56"
                      [height]="56"
                    />
                    <div>
                      <h2 class="pos-card__name">{{ p.name }}</h2>
                      <p class="pos-card__meta">
                        {{ p.variants.length }}
                        {{ p.variants.length === 1 ? 'variant' : 'variants' }}
                        <span class="pos-card__cat"> · {{ p.categoryName }}</span>
                      </p>
                    </div>
                  </header>
                  <ul class="pos-card__variants">
                    @for (v of packVariants(p); track v.variantId) {
                      <li class="pos-row" [class.pos-row--out]="!v.inStock">
                        <div class="pos-row__copy">
                          <p class="pos-row__pack">
                            {{ packLabel(v) }} · {{ v.unitPrice | currency: 'INR' : 'symbol' : '1.0-0' }}
                          </p>
                          @if (v.trackInventory) {
                            <p class="pos-row__stock">{{ v.quantityOnHand }} in stock</p>
                          }
                        </div>
                        <button
                          type="button"
                          class="pos-add"
                          [disabled]="!canAddVariant(v)"
                          [attr.aria-label]="'Add ' + p.name + ' ' + packLabel(v)"
                          (click)="addVariant(p, v)"
                        >
                          +
                        </button>
                      </li>
                    }
                  </ul>
                </li>
              } @empty {
                <li class="pos__empty jp-muted">No products match your search.</li>
              }
            </ul>
          </section>

          <aside class="pos__order" [class.pos__order--open]="orderOpen()" aria-label="Current order">
            <div class="pos__order-panel">
              <header class="pos__order-head">
                <div>
                  <p class="jp-eyebrow">Current sale</p>
                  <h2 class="jp-h3">Order</h2>
                </div>
                <button type="button" class="pos__icon-btn" aria-label="Close order" (click)="orderOpen.set(false)">
                  <jp-icon name="x" [size]="18" />
                </button>
              </header>

              @if (!cart().length) {
                <p class="jp-muted">Tap + to add items.</p>
              } @else {
                <ul class="pos__cart">
                  @for (line of cart(); track line.variantId) {
                    <li>
                      <jp-catalog-image
                        class="pos__cart-img"
                        [src]="line.imageUrl ?? ''"
                        [alt]="line.productName"
                        [width]="48"
                        [height]="48"
                      />
                      <div>
                        <strong>{{ displayProductName(line.productName) }}</strong>
                        <span class="jp-small jp-muted">{{ line.packLabel }}</span>
                      </div>
                      <div class="pos__qty">
                        <button type="button" aria-label="Decrease" (click)="changeQty(line.variantId, -1)">−</button>
                        <span>{{ line.quantity }}</span>
                        <button
                          type="button"
                          aria-label="Increase"
                          [disabled]="!canIncreaseLine(line)"
                          (click)="changeQty(line.variantId, 1)"
                        >
                          +
                        </button>
                      </div>
                      <span class="pos__line-total">{{ lineGrand(line) | currency: 'INR' : 'symbol' : '1.0-0' }}</span>
                    </li>
                  }
                </ul>
                <dl class="pos__totals">
                  <div class="pos__totals-grand"><dt>Total due</dt><dd>{{ cartTotal() | currency: 'INR' }}</dd></div>
                </dl>
              }

              <form class="pos__checkout" [formGroup]="checkout" (ngSubmit)="completeSale()" novalidate>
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

                <div class="pos__pay" role="group" aria-label="Payment method">
                  <button
                    type="button"
                    class="pos__pay-btn"
                    [class.pos__pay-btn--on]="checkout.controls.paymentMode.value === 'Cash'"
                    (click)="setPaymentMode('Cash')"
                  >
                    Cash
                  </button>
                  <button
                    type="button"
                    class="pos__pay-btn"
                    [class.pos__pay-btn--on]="checkout.controls.paymentMode.value === 'Upi'"
                    (click)="setPaymentMode('Upi')"
                  >
                    UPI
                  </button>
                  <button
                    type="button"
                    class="pos__pay-btn"
                    [class.pos__pay-btn--on]="checkout.controls.paymentMode.value === 'Mixed'"
                    (click)="setPaymentMode('Mixed')"
                  >
                    Cash + UPI
                  </button>
                </div>
                <input type="hidden" formControlName="paymentMode" />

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
            </div>
          </aside>
        </div>

        @if (cart().length && !orderOpen()) {
          <div class="pos__bar-wrap">
            <button type="button" class="pos__bar" (click)="orderOpen.set(true)">
              <span class="pos__bar-copy">
                <span class="pos__bar-kicker pos__bar-kicker--desk">Current order</span>
                <span class="pos__bar-kicker pos__bar-kicker--mob">{{ cartCount() }} items in cart</span>
                <span class="pos__bar-value pos__bar-value--desk"
                  >{{ cartCount() }} {{ cartCount() === 1 ? 'item' : 'items' }} ·
                  {{ cartTotal() | currency: 'INR' : 'symbol' : '1.0-0' }}</span
                >
                <span class="pos__bar-value pos__bar-value--mob">{{ cartTotal() | currency: 'INR' }}</span>
              </span>
              <span class="pos__bar-cta pos__bar-cta--desk">View order →</span>
              <span class="pos__bar-cta pos__bar-cta--mob">View cart →</span>
            </button>
          </div>
        }
      }
    </div>
  `,
  styleUrl: './staff-counter.page.scss',
})
export class StaffCounterPage implements OnInit {
  private readonly staffApi = inject(StaffCounterService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly searchInput = viewChild<ElementRef<HTMLInputElement>>('searchInput');

  protected readonly staffName = computed(() => this.auth.user()?.fullName ?? 'Staff');
  protected readonly searchPlaceholder = computed(() =>
    this.isDesktop() ? 'Search product or SKU…' : 'Search products or SKU',
  );
  private readonly isDesktop = signal(false);
  protected readonly products = signal<readonly StaffCatalogProduct[]>([]);
  protected readonly search = signal('');
  protected readonly categoryFilter = signal('');
  protected readonly cart = signal<StaffCartLine[]>([]);
  protected readonly catalogError = signal(false);
  protected readonly saving = signal(false);
  protected readonly saleProblem = signal<string | null>(null);
  protected readonly checkoutSubmitted = signal(false);
  protected readonly customerLookup = signal<{ fullName: string } | null>(null);
  protected readonly orderOpen = signal(false);
  private lookupGeneration = 0;

  protected packLabel(variant: StaffCatalogVariant): string {
    return formatPackLabel(variant.netWeightGrams, variant.name);
  }

  protected displayProductName(name: string): string {
    return formatPackLabelReadable(name);
  }

  protected packVariants(product: StaffCatalogProduct): StaffCatalogProduct['variants'] {
    return sortVariantsByPackSize(product.variants);
  }

  protected readonly categories = computed(() => {
    const names = new Set<string>();
    for (const p of this.products()) {
      if (p.categoryName) {
        names.add(p.categoryName);
      }
    }
    return [...names].sort((a, b) => a.localeCompare(b));
  });

  protected readonly filteredProducts = computed(() => {
    const q = this.search().trim().toLowerCase();
    const cat = this.categoryFilter();
    return this.products().filter((p) => {
      if (cat && p.categoryName !== cat) {
        return false;
      }
      if (!q) {
        return true;
      }
      return (
        p.name.toLowerCase().includes(q) ||
        p.categoryName.toLowerCase().includes(q) ||
        p.variants.some((v) => v.sku.toLowerCase().includes(q) || v.name.toLowerCase().includes(q))
      );
    });
  });

  protected readonly cartSubtotal = computed(() => cartSubtotal(this.cart()));
  protected readonly cartTotal = computed(() => cartGrandTotal(this.cart()));
  protected readonly cartCount = computed(() => this.cart().reduce((n, l) => n + l.quantity, 0));
  protected readonly lineGrand = lineGrandTotal;

  protected readonly checkout = this.fb.group({
    customerName: ['', [Validators.required, Validators.maxLength(100)]],
    customerMobile: ['', [Validators.required, indianMobile]],
    paymentMode: ['Cash' as PaymentChoice, [Validators.required]],
    cashAmount: [0, [Validators.min(0)]],
    upiAmount: [0, [Validators.min(0)]],
    note: ['', [Validators.maxLength(500)]],
  });

  ngOnInit(): void {
    if (typeof window !== 'undefined') {
      const mq = window.matchMedia('(min-width: 768px)');
      const sync = () => this.isDesktop.set(mq.matches);
      sync();
      mq.addEventListener('change', sync);
      this.destroyRef.onDestroy(() => mq.removeEventListener('change', sync));
    }
    void this.loadCatalog();
  }

  @HostListener('document:keydown', ['$event'])
  protected onGlobalKey(event: KeyboardEvent): void {
    if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
      event.preventDefault();
      this.searchInput()?.nativeElement.focus();
    }
    if (event.key === 'Escape') {
      this.orderOpen.set(false);
    }
  }

  protected onSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
  }

  protected setPaymentMode(mode: PaymentChoice): void {
    this.checkout.controls.paymentMode.setValue(mode);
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
      const catalog = await this.staffApi.catalog();
      this.products.set(catalog);
      this.syncCartWithCatalog(catalog);
    } catch {
      this.catalogError.set(true);
    }
  }

  protected catalogVariant(variantId: string): StaffCatalogVariant | undefined {
    for (const product of this.products()) {
      const variant = product.variants.find((v) => v.variantId === variantId);
      if (variant) {
        return variant;
      }
    }

    return undefined;
  }

  protected cartQuantityFor(variantId: string): number {
    return this.cart().find((l) => l.variantId === variantId)?.quantity ?? 0;
  }

  protected canAddVariant(variant: StaffCatalogVariant): boolean {
    return canIncreaseCartQuantity(this.cartQuantityFor(variant.variantId), variant);
  }

  protected canIncreaseLine(line: StaffCartLine): boolean {
    const variant = this.catalogVariant(line.variantId);
    if (variant) {
      return canIncreaseCartQuantity(line.quantity, variant);
    }

    return canIncreaseCartQuantity(line.quantity, {
      trackInventory: line.trackInventory,
      quantityOnHand: line.quantityOnHand,
      inStock: line.quantityOnHand > 0 || !line.trackInventory,
    });
  }

  protected addVariant(product: StaffCatalogProduct, variant: StaffCatalogVariant): void {
    if (!this.canAddVariant(variant)) {
      return;
    }

    this.cart.update((lines) => {
      const existing = lines.find((l) => l.variantId === variant.variantId);
      if (existing) {
        const nextQty = clampCartQuantity(existing.quantity + 1, {
          trackInventory: variant.trackInventory,
          quantityOnHand: variant.quantityOnHand,
        });
        return lines.map((l) =>
          l.variantId === variant.variantId
            ? {
                ...l,
                quantity: nextQty,
                quantityOnHand: variant.quantityOnHand,
                trackInventory: variant.trackInventory,
              }
            : l,
        );
      }

      return [
        ...lines,
        {
          variantId: variant.variantId,
          productName: product.name,
          variantName: variant.name,
          packLabel: this.packLabel(variant),
          imageUrl: product.imageUrl,
          unitPrice: variant.unitPrice,
          taxRatePercent: variant.taxRatePercent ?? 0,
          trackInventory: variant.trackInventory,
          quantityOnHand: variant.quantityOnHand,
          quantity: 1,
        },
      ];
    });
  }

  protected changeQty(variantId: string, delta: number): void {
    this.cart.update((lines) =>
      lines
        .map((l) => {
          if (l.variantId !== variantId) {
            return l;
          }

          const variant = this.catalogVariant(variantId);
          const stock = {
            trackInventory: variant?.trackInventory ?? l.trackInventory,
            quantityOnHand: variant?.quantityOnHand ?? l.quantityOnHand,
          };
          if (delta > 0 && !canIncreaseCartQuantity(l.quantity, variant ?? { ...stock, inStock: true })) {
            return l;
          }

          return { ...l, ...stock, quantity: clampCartQuantity(l.quantity + delta, stock) };
        })
        .filter((l) => l.quantity > 0),
    );
  }

  private syncCartWithCatalog(catalog: readonly StaffCatalogProduct[]): void {
    this.cart.update((lines) =>
      lines
        .map((line) => {
          let variant: StaffCatalogVariant | undefined;
          for (const product of catalog) {
            variant = product.variants.find((v) => v.variantId === line.variantId);
            if (variant) {
              break;
            }
          }

          if (!variant) {
            return line;
          }

          return {
            ...line,
            trackInventory: variant.trackInventory,
            quantityOnHand: variant.quantityOnHand,
            unitPrice: variant.unitPrice,
            quantity: clampCartQuantity(line.quantity, variant),
          };
        })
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
      this.orderOpen.set(false);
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
    this.auth.logout().subscribe(() =>
      void this.router.navigate(['/auth/login'], { queryParams: { returnUrl: '/staff/counter' } }),
    );
  }
}
