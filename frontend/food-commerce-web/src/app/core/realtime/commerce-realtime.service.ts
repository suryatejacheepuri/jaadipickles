import { isPlatformBrowser } from '@angular/common';
import { inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { API_BASE_URL } from '../api/api';
import { resolveCommerceHubUrl } from '../api/resolve-api-base-url';
import { CartService } from '../cart/cart.service';
import { CatalogService } from '../catalog/catalog.service';
import { ToastService } from '../../shared/ui/toast';

export interface LiveVariantPrice {
  readonly variantId: string;
  readonly productId: string;
  readonly productSlug: string;
  readonly priceVersion: number;
  readonly effectivePrice: number;
  readonly currency: string;
}

export interface LiveVariantStock {
  readonly variantId: string;
  readonly productId: string;
  readonly productSlug: string;
  readonly quantityAvailable: number;
  readonly inStock: boolean;
}

@Injectable({ providedIn: 'root' })
export class CommerceRealtimeService {
  private readonly api = inject(API_BASE_URL);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly cart = inject(CartService);
  private readonly catalog = inject(CatalogService);
  private readonly toasts = inject(ToastService);

  private connection: signalR.HubConnection | null = null;

  private readonly priceMap = signal<Readonly<Record<string, LiveVariantPrice>>>({});
  private readonly stockMap = signal<Readonly<Record<string, LiveVariantStock>>>({});

  readonly livePrices = this.priceMap.asReadonly();
  readonly liveStock = this.stockMap.asReadonly();

  start(): void {
    if (!this.isBrowser || this.connection) {
      return;
    }

    const hubUrl = resolveCommerceHubUrl(this.api);
    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl, { withCredentials: true })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .build();

    this.connection.on('priceChanged', (evt: LiveVariantPrice) => {
      this.priceMap.update((m) => ({ ...m, [evt.variantId]: evt }));
      const inCart = this.cart.cart().lines.some((l) => l.variantId === evt.variantId);
      if (inCart) {
        this.toasts.show('A price in your bag was updated. Totals will refresh.', 'info');
      } else {
        this.toasts.show('A product price was updated on the shop.', 'info', 3500);
      }

      void this.cart.refresh();
      this.catalog.patchLivePrice(evt);
    });

    this.connection.on('inventoryChanged', (evt: LiveVariantStock) => {
      this.stockMap.update((m) => ({ ...m, [evt.variantId]: evt }));
      void this.cart.refresh();
      this.catalog.patchLiveStock(evt);
    });

    this.connection.on('availabilityChanged', () => {
      void this.cart.refresh();
      void this.catalog.invalidateStorefrontCaches();
    });

    this.connection.on('categoryVisibilityChanged', () => {
      void this.catalog.invalidateNavigation();
    });

    this.connection.on('bannerChanged', () => {
      void this.catalog.invalidateHomepage();
    });

    this.connection.onreconnected(() => {
      void this.reconcile();
    });

    void this.connection
      .start()
      .then(() => this.reconcile())
      .catch(() => undefined);
  }

  priceForVariant(variantId: string, fallback: number): number {
    return this.priceMap()[variantId]?.effectivePrice ?? fallback;
  }

  inStockForVariant(variantId: string, fallback: boolean): boolean {
    return this.stockMap()[variantId]?.inStock ?? fallback;
  }

  private async reconcile(): Promise<void> {
    await Promise.all([this.cart.refresh(), this.catalog.invalidateStorefrontCaches()]);
  }
}