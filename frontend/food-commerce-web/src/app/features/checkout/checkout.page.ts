import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CheckoutService } from '../../core/checkout/checkout.service';
import { CheckoutPreview, UpsertAddress } from '../../core/checkout/checkout.models';
import { CartService } from '../../core/cart/cart.service';
import { toApiProblem } from '../../core/api/api';
import { SeoService } from '../../core/seo/seo.service';
import { Button } from '../../shared/ui/button';
import { Field, Input } from '../../shared/ui/field';
import { Alert, EmptyState, ErrorState, Skeleton } from '../../shared/ui/feedback';
import { POSTAL_CODE_PATTERN } from '../../core/validation/postal-code';
import { controlError, indianMobile } from '../../shared/validation/validators';

const INDIAN_STATES = [
  'Andhra Pradesh',
  'Karnataka',
  'Kerala',
  'Maharashtra',
  'Tamil Nadu',
  'Telangana',
  'Delhi',
  'Gujarat',
  'Rajasthan',
  'West Bengal',
] as const;

@Component({
  selector: 'jp-checkout-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Button, Field, Input, Alert, EmptyState, ErrorState, Skeleton],
  template: `
    <div class="jp-container checkout">
      <h1 class="jp-h1">Checkout</h1>
      <p class="jp-lead jp-muted">Delivery details and payment. Your order total is shown before you pay.</p>

      @switch (status()) {
        @case ('loading') {
          <jp-skeleton width="100%" height="320px" />
        }
        @case ('error') {
          <jp-error-state heading="Checkout is unavailable" [description]="errorMessage()" (retry)="load()" />
        }
        @default {
          @if (!preview()?.cart.itemCount) {
            <jp-empty-state heading="Your bag is empty" description="Add items before checkout.">
              <a jpButton routerLink="/shop">Shop now</a>
            </jp-empty-state>
          } @else {
            <div class="checkout__layout" data-testid="checkout-layout">
              <section class="checkout__panel">
                <h2 class="jp-h3">Delivery address</h2>
                @if (savedAddresses().length) {
                  <div class="address-list" data-testid="saved-addresses">
                    @for (addr of savedAddresses(); track addr.id) {
                      <label class="address-card" [class.address-card--selected]="selectedAddressId() === addr.id">
                        <input
                          type="radio"
                          name="address"
                          [value]="addr.id"
                          [checked]="selectedAddressId() === addr.id"
                          (change)="selectSaved(addr.id)"
                        />
                        <span>
                          <strong>{{ addr.label }}</strong> · {{ addr.fullName }}
                          <span class="jp-small jp-muted block">{{ formatAddress(addr) }}</span>
                        </span>
                      </label>
                    }
                    <label class="address-card" [class.address-card--selected]="useNewAddress()">
                      <input type="radio" name="address" [checked]="useNewAddress()" (change)="selectNew()" />
                      <span>Use a new address</span>
                    </label>
                  </div>
                }
                @if (useNewAddress() || !savedAddresses().length) {
                  <form class="address-form" [formGroup]="addressForm" data-testid="address-form">
                    <jp-field label="Label" [error]="fieldError('label', 'Label')">
                      <input jpInput formControlName="label" type="text" />
                    </jp-field>
                    <jp-field label="Full name" [error]="fieldError('fullName', 'Full name')">
                      <input jpInput formControlName="fullName" type="text" autocomplete="name" />
                    </jp-field>
                    <jp-field label="Mobile number" [error]="fieldError('mobileNumber', 'Mobile')" hasPrefix>
                      <span jpPrefix>+91</span>
                      <input jpInput formControlName="mobileNumber" type="tel" inputmode="numeric" />
                    </jp-field>
                    <jp-field label="Address line 1" [error]="fieldError('line1', 'Address')">
                      <input jpInput formControlName="line1" type="text" autocomplete="address-line1" />
                    </jp-field>
                    <jp-field label="Address line 2 (optional)">
                      <input jpInput formControlName="line2" type="text" />
                    </jp-field>
                    <jp-field label="Landmark (optional)">
                      <input jpInput formControlName="landmark" type="text" />
                    </jp-field>
                    <div class="address-form__row">
                      <jp-field label="City" [error]="fieldError('city', 'City')">
                        <input jpInput formControlName="city" type="text" />
                      </jp-field>
                      <label class="jp-field">
                        <span class="jp-field__label">State</span>
                        <select class="jp-input" formControlName="state">
                          @for (st of states; track st) {
                            <option [value]="st">{{ st }}</option>
                          }
                        </select>
                      </label>
                    </div>
                    <jp-field label="Postal / ZIP code" [error]="fieldError('postalCode', 'Postal code')">
                      <input jpInput formControlName="postalCode" type="text" autocapitalize="characters" maxlength="10" />
                    </jp-field>
                    <label class="checkout__checkbox">
                      <input type="checkbox" formControlName="saveNewAddress" />
                      Save this address for next time
                    </label>
                  </form>
                }
                <jp-field label="Order note (optional)">
                  <input jpInput [formControl]="noteControl" type="text" maxlength="500" />
                </jp-field>
              </section>

              <aside class="checkout__summary" data-testid="checkout-summary">
                <h2 class="jp-h3">Order summary</h2>
                <ul class="checkout-lines">
                  @for (line of preview()!.cart.lines; track line.id) {
                    <li>
                      <span>{{ line.quantity }}× {{ line.productName }}</span>
                      <span>{{ format(line.lineTotal) }}</span>
                    </li>
                  }
                </ul>
                <dl class="summary-rows">
                  <div><dt>Subtotal</dt><dd data-testid="checkout-subtotal">{{ format(totals().subtotal) }}</dd></div>
                  <div><dt>GST</dt><dd>{{ format(totals().taxTotal) }}</dd></div>
                  <div>
                    <dt>Delivery</dt>
                    <dd data-testid="checkout-delivery">{{ totals().deliveryTotal === 0 ? 'Free' : format(totals().deliveryTotal) }}</dd>
                  </div>
                  <div class="summary-rows__total">
                    <dt>Payable</dt>
                    <dd data-testid="checkout-grand-total">{{ format(totals().grandTotal) }}</dd>
                  </div>
                </dl>
                @if (payError()) {
                  <jp-alert tone="danger" [heading]="payError()!" />
                }
                <button
                  jpButton
                  type="button"
                  class="checkout__pay"
                  data-testid="checkout-pay"
                  [disabled]="busy() || !canPay()"
                  (click)="pay()"
                >
                  {{ busy() ? 'Processing…' : 'Pay securely' }}
                </button>
                <p class="jp-small jp-muted">Secured by Razorpay. Jaadi never stores card details.</p>
                <a class="jp-small" routerLink="/cart">← Back to bag</a>
              </aside>
            </div>
          }
        }
      }
    </div>
  `,
  styles: `
    .checkout__layout {
      display: grid;
      gap: var(--jp-space-8);
      margin-top: var(--jp-space-8);
    }
    @media (min-width: 900px) {
      .checkout__layout {
        grid-template-columns: 1fr minmax(280px, 360px);
        align-items: start;
      }
    }
    .checkout__panel,
    .checkout__summary {
      padding: var(--jp-space-6);
      border: 1px solid var(--jp-color-border-subtle);
      border-radius: var(--jp-radius-lg);
      background: var(--jp-color-surface);
    }
    .address-list {
      display: flex;
      flex-direction: column;
      gap: var(--jp-space-3);
      margin-bottom: var(--jp-space-6);
    }
    .address-card {
      display: flex;
      gap: var(--jp-space-3);
      padding: var(--jp-space-4);
      border: 1px solid var(--jp-color-border-subtle);
      border-radius: var(--jp-radius-md);
      cursor: pointer;
    }
    .address-card--selected {
      border-color: var(--jp-color-accent);
      box-shadow: 0 0 0 1px var(--jp-color-accent);
    }
    .address-form {
      display: flex;
      flex-direction: column;
      gap: var(--jp-space-4);
    }
    .address-form__row {
      display: grid;
      gap: var(--jp-space-4);
      grid-template-columns: 1fr 1fr;
    }
    .checkout__checkbox {
      display: flex;
      gap: var(--jp-space-2);
      align-items: center;
      font-size: var(--jp-text-sm);
    }
    .checkout-lines {
      list-style: none;
      padding: 0;
      margin: var(--jp-space-4) 0;
      display: flex;
      flex-direction: column;
      gap: var(--jp-space-2);
    }
    .checkout-lines li {
      display: flex;
      justify-content: space-between;
      gap: var(--jp-space-4);
      font-size: var(--jp-text-sm);
    }
    .summary-rows {
      margin: 0;
    }
    .summary-rows > div {
      display: flex;
      justify-content: space-between;
      padding: var(--jp-space-2) 0;
      font-size: var(--jp-text-sm);
    }
    .summary-rows__total {
      font-weight: 600;
      font-size: var(--jp-text-md);
      border-top: 1px solid var(--jp-color-border-subtle);
      margin-top: var(--jp-space-2);
      padding-top: var(--jp-space-3);
    }
    .checkout__pay {
      width: 100%;
      margin-top: var(--jp-space-4);
    }
    .block {
      display: block;
    }
  `,
})
export class CheckoutPage implements OnInit {
  private readonly checkout = inject(CheckoutService);
  private readonly cartService = inject(CartService);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly seo = inject(SeoService);

  readonly states = INDIAN_STATES;
  readonly status = signal<'loading' | 'ready' | 'error'>('loading');
  readonly preview = signal<CheckoutPreview | null>(null);
  readonly errorMessage = signal('');
  readonly busy = signal(false);
  readonly payError = signal<string | null>(null);
  readonly selectedAddressId = signal<string | null>(null);
  readonly useNewAddress = signal(true);
  readonly addressSubmitted = signal(false);

  readonly savedAddresses = computed(() => this.preview()?.savedAddresses ?? []);
  readonly totals = computed(() => this.preview()!.cart.totals);

  readonly addressForm = this.fb.nonNullable.group({
    label: ['Home', Validators.required],
    fullName: ['', Validators.required],
    mobileNumber: ['', [Validators.required, indianMobile]],
    line1: ['', Validators.required],
    line2: [''],
    landmark: [''],
    city: ['', Validators.required],
    state: [INDIAN_STATES[0], Validators.required],
    postalCode: ['', [Validators.required, Validators.pattern(POSTAL_CODE_PATTERN), Validators.maxLength(10)]],
    countryCode: ['IN'],
    saveNewAddress: [true],
  });

  readonly noteControl = this.fb.nonNullable.control('');

  ngOnInit(): void {
    this.seo.setPage({ title: 'Checkout', noindex: true });
    void this.load();
  }

  fieldError(name: keyof typeof this.addressForm.controls, label: string): string | null {
    return controlError(this.addressForm.controls[name], label, this.addressSubmitted());
  }

  async load(): Promise<void> {
    this.status.set('loading');
    try {
      const data = await this.checkout.preview();
      this.preview.set(data);
      const defaultAddr = data.savedAddresses.find((a) => a.isDefault) ?? data.savedAddresses[0];
      if (defaultAddr) {
        this.selectedAddressId.set(defaultAddr.id);
        this.useNewAddress.set(false);
      } else {
        this.useNewAddress.set(true);
        this.addressForm.patchValue({
          fullName: data.customerName,
          mobileNumber: data.customerMobile.replace(/^\+91/, ''),
        });
      }
      this.status.set('ready');
    } catch (e) {
      this.errorMessage.set(toApiProblem(e).title);
      this.status.set('error');
    }
  }

  selectSaved(id: string): void {
    this.selectedAddressId.set(id);
    this.useNewAddress.set(false);
  }

  selectNew(): void {
    this.useNewAddress.set(true);
    this.selectedAddressId.set(null);
  }

  canPay(): boolean {
    if (this.useNewAddress() || !this.savedAddresses().length) {
      return this.addressForm.valid;
    }
    return !!this.selectedAddressId();
  }

  async pay(): Promise<void> {
    const preview = this.preview();
    if (!preview) {
      return;
    }

    this.payError.set(null);
    this.addressSubmitted.set(true);
    if (!this.canPay()) {
      this.addressForm.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    try {
      const idempotencyKey = crypto.randomUUID();
      let newAddress: UpsertAddress | null = null;
      if (this.useNewAddress() || !this.savedAddresses().length) {
        const v = this.addressForm.getRawValue();
        newAddress = {
          label: v.label,
          fullName: v.fullName,
          mobileNumber: v.mobileNumber,
          line1: v.line1,
          line2: v.line2 || '',
          landmark: v.landmark || '',
          city: v.city,
          state: v.state,
          postalCode: v.postalCode,
          countryCode: v.countryCode,
          isDefault: v.saveNewAddress,
        };
      }

      const session = await this.checkout.placeOrder({
        addressId: this.useNewAddress() ? null : this.selectedAddressId(),
        newAddress,
        saveNewAddress: this.addressForm.controls.saveNewAddress.value,
        cartRowVersion: preview.cart.rowVersion,
        customerNote: this.noteControl.value,
        idempotencyKey,
      });

      await this.cartService.refresh();

      if (session.checkoutMode === 'Simulated') {
        await this.checkout.completeSimulatedPayment(session.orderId);
        await this.router.navigate(['/checkout/complete', session.orderId]);
        return;
      }

      try {
        const result = await this.checkout.openRazorpayCheckout(session);
        await this.checkout.verifyPayment(session.orderId, result.paymentId, result.orderId, result.signature);
        await this.router.navigate(['/checkout/complete', session.orderId]);
      } catch (e) {
        const msg = e instanceof Error ? e.message : 'Payment could not be completed.';
        this.payError.set(msg);
        await this.router.navigate(['/checkout/payment', session.orderId]);
      }
    } catch (e) {
      this.payError.set(toApiProblem(e).title);
    } finally {
      this.busy.set(false);
    }
  }

  format(amount: number): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(amount);
  }

  formatAddress(addr: { line1: string; line2: string | null; city: string; state: string; postalCode: string }): string {
    return [addr.line1, addr.line2, `${addr.city}, ${addr.state} ${addr.postalCode}`].filter(Boolean).join(', ');
  }
}