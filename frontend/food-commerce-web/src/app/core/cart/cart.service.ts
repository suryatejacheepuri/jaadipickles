import { HttpClient, HttpContext } from '@angular/common/http';
import { computed, inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL, CSRF_HEADER } from '../api/api';
import { AuthService } from '../auth/auth.service';
import { Cart } from './cart.models';

type LoadStatus = 'idle' | 'loading' | 'ready' | 'error';

const EMPTY_CART: Cart = {
  id: '',
  rowVersion: '',
  lines: [],
  totals: {
    subtotal: 0,
    discountTotal: 0,
    taxTotal: 0,
    deliveryTotal: 0,
    grandTotal: 0,
    currency: 'INR',
    couponCode: null,
    freeDelivery: false,
  },
  issues: [],
  itemCount: 0,
};

@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(API_BASE_URL);
  private readonly auth = inject(AuthService);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly cartSignal = signal<Cart>(EMPTY_CART);
  private readonly statusSignal = signal<LoadStatus>('idle');
  private refreshInFlight: Promise<void> | null = null;

  readonly cart = this.cartSignal.asReadonly();
  readonly status = this.statusSignal.asReadonly();
  readonly itemCount = computed(() => this.cartSignal().itemCount);
  readonly hasPriceChanges = computed(() => this.cartSignal().lines.some((l) => l.priceChanged));

  private cartOptions() {
    return {
      withCredentials: true,
      headers: { [CSRF_HEADER.name]: CSRF_HEADER.value },
      context: new HttpContext(),
    };
  }

  async ensureLoaded(): Promise<void> {
    if (!this.isBrowser) {
      return;
    }

    if (this.statusSignal() === 'ready' || this.statusSignal() === 'loading') {
      return;
    }

    await this.refresh();
  }

  async refresh(): Promise<void> {
    if (!this.isBrowser) {
      return;
    }

    this.refreshInFlight ??= this.loadCartInternal();
    try {
      await this.refreshInFlight;
    } finally {
      this.refreshInFlight = null;
    }
  }

  private async loadCartInternal(): Promise<void> {
    this.statusSignal.set('loading');
    try {
      const cart = await firstValueFrom(this.http.get<Cart>(`${this.api}/cart`, this.cartOptions()));
      this.cartSignal.set(cart);
      this.statusSignal.set('ready');
    } catch {
      this.statusSignal.set('error');
    }
  }

  async addVariant(variantId: string, quantity = 1): Promise<Cart> {
    try {
      const cart = await firstValueFrom(
        this.http.post<Cart>(`${this.api}/cart/items`, { variantId, quantity }, this.cartOptions()),
      );
      this.cartSignal.set(cart);
      this.statusSignal.set('ready');
      return cart;
    } catch (err) {
      this.statusSignal.set('error');
      throw err;
    }
  }

  async updateQuantity(itemId: string, quantity: number): Promise<Cart> {
    const cart = await firstValueFrom(
      this.http.patch<Cart>(
        `${this.api}/cart/items/${itemId}`,
        { quantity, rowVersion: this.decodeRowVersion(this.cartSignal().rowVersion) },
        this.cartOptions(),
      ),
    );
    this.cartSignal.set(cart);
    return cart;
  }

  async changeVariant(itemId: string, variantId: string, quantity: number): Promise<Cart> {
    const cart = await firstValueFrom(
      this.http.put<Cart>(
        `${this.api}/cart/items/${itemId}/variant`,
        { variantId, quantity, rowVersion: this.decodeRowVersion(this.cartSignal().rowVersion) },
        this.cartOptions(),
      ),
    );
    this.cartSignal.set(cart);
    return cart;
  }

  async removeItem(itemId: string): Promise<Cart> {
    const cart = await firstValueFrom(
      this.http.delete<Cart>(`${this.api}/cart/items/${itemId}`, {
        ...this.cartOptions(),
        body: { rowVersion: this.decodeRowVersion(this.cartSignal().rowVersion) },
      }),
    );
    this.cartSignal.set(cart);
    return cart;
  }

  async acknowledgePrices(): Promise<Cart> {
    const cart = await firstValueFrom(
      this.http.post<Cart>(
        `${this.api}/cart/acknowledge-prices`,
        { rowVersion: this.decodeRowVersion(this.cartSignal().rowVersion) },
        this.cartOptions(),
      ),
    );
    this.cartSignal.set(cart);
    return cart;
  }

  async mergeGuestAfterLogin(): Promise<void> {
    if (!this.auth.isAuthenticated()) {
      return;
    }

    const guestId = this.readGuestIdCookie();
    if (!guestId) {
      await this.refresh();
      return;
    }

    try {
      const cart = await firstValueFrom(
        this.http.post<Cart>(`${this.api}/cart/merge`, { guestId }, this.cartOptions()),
      );
      this.cartSignal.set(cart);
      this.statusSignal.set('ready');
    } catch {
      await this.refresh();
    }
  }

  private readGuestIdCookie(): string | null {
    if (!this.isBrowser) {
      return null;
    }

    const match = /(?:^|;\s*)__Secure-jp_guest_cart=([^;]+)/.exec(document.cookie);
    return match?.[1] ?? null;
  }

  private decodeRowVersion(rowVersion: string): string {
    return rowVersion || '';
  }
}