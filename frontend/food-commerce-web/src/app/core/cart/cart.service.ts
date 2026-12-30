import { HttpClient, HttpContext, HttpHeaders } from '@angular/common/http';
import { computed, inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL, CSRF_HEADER } from '../api/api';
import { AuthService } from '../auth/auth.service';
import { Cart } from './cart.models';
import {
  GUEST_CART_HEADER,
  GUEST_CART_SESSION_KEY,
  readGuestCartSession,
  writeGuestCartSession,
} from './guest-cart-session';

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
    let headers = new HttpHeaders({ [CSRF_HEADER.name]: CSRF_HEADER.value });
    for (const [name, value] of Object.entries(this.guestCartHeaders())) {
      headers = headers.set(name, value);
    }

    return {
      withCredentials: true,
      headers,
      context: new HttpContext(),
    };
  }

  private guestCartHeaders(): Record<string, string> {
    if (!this.isBrowser || this.auth.isAuthenticated()) {
      return {};
    }

    const guestId = readGuestCartSession(sessionStorage) ?? this.readGuestIdCookie();
    return guestId ? { [GUEST_CART_HEADER]: guestId } : {};
  }

  private persistGuestSession(cart: Cart): void {
    if (!this.isBrowser || this.auth.isAuthenticated()) {
      return;
    }

    writeGuestCartSession(sessionStorage, cart.guestSessionId);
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
      this.persistGuestSession(cart);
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
      this.persistGuestSession(cart);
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
    this.persistGuestSession(cart);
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
    this.persistGuestSession(cart);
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
    this.persistGuestSession(cart);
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
    this.persistGuestSession(cart);
    return cart;
  }

  async mergeGuestAfterLogin(): Promise<void> {
    if (!this.auth.isAuthenticated()) {
      return;
    }

    const guestId = readGuestCartSession(sessionStorage) ?? this.readGuestIdCookie();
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
      sessionStorage.removeItem(GUEST_CART_SESSION_KEY);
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