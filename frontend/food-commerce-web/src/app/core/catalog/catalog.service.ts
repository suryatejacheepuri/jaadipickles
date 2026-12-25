import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { catchError, map, Observable, tap, throwError } from 'rxjs';
import { API_BASE_URL } from '../api/api';
import type { LiveVariantPrice, LiveVariantStock } from '../realtime/commerce-realtime.service';
import {
  CategoryPage,
  Homepage,
  NavigationItem,
  ProductDetail,
  ProductListPage,
  ProductListParams,
  SubscribeNewsletterRequest,
  SubscribeNewsletterResponse,
  SubmitContactRequest,
  SubmitContactResponse,
} from './catalog.models';

export type CatalogLoadStatus = 'idle' | 'loading' | 'ready' | 'error';

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(API_BASE_URL);

  private readonly navigationItems = signal<readonly NavigationItem[]>([]);
  private readonly navigationStatus = signal<CatalogLoadStatus>('idle');

  readonly navigation = this.navigationItems.asReadonly();
  readonly navigationLoadStatus = this.navigationStatus.asReadonly();

  ensureNavigationLoaded(): void {
    if (this.navigationStatus() !== 'idle') {
      return;
    }
    this.reloadNavigation().subscribe({ error: () => undefined });
  }

  reloadNavigation(): Observable<readonly NavigationItem[]> {
    this.navigationStatus.set('loading');
    return this.http.get<readonly NavigationItem[]>(`${this.api}/storefront/navigation`).pipe(
      tap((items) => {
        this.navigationItems.set(items);
        this.navigationStatus.set('ready');
      }),
      catchError((err) => {
        this.navigationStatus.set('error');
        return throwError(() => err);
      }),
    );
  }

  getHomepage(): Observable<Homepage> {
    return this.http.get<Homepage>(`${this.api}/storefront/homepage`);
  }

  getCategory(slug: string): Observable<CategoryPage> {
    return this.http.get<CategoryPage>(`${this.api}/storefront/categories/${encodeURIComponent(slug)}`);
  }

  listProducts(params: ProductListParams): Observable<ProductListPage> {
    let httpParams = new HttpParams();
    if (params.q) {
      httpParams = httpParams.set('q', params.q);
    }
    if (params.categorySlug) {
      httpParams = httpParams.set('categorySlug', params.categorySlug);
    }
    if (params.minPrice != null) {
      httpParams = httpParams.set('minPrice', String(params.minPrice));
    }
    if (params.maxPrice != null) {
      httpParams = httpParams.set('maxPrice', String(params.maxPrice));
    }
    if (params.sort) {
      httpParams = httpParams.set('sort', params.sort);
    }
    if (params.cursor) {
      httpParams = httpParams.set('cursor', params.cursor);
    }
    if (params.pageSize != null) {
      httpParams = httpParams.set('pageSize', String(params.pageSize));
    }
    if (params.inStockOnly) {
      httpParams = httpParams.set('inStockOnly', 'true');
    }
    return this.http.get<ProductListPage>(`${this.api}/storefront/products`, { params: httpParams });
  }

  getProduct(slug: string): Observable<ProductDetail> {
    return this.http.get<ProductDetail>(`${this.api}/storefront/products/${encodeURIComponent(slug)}`);
  }

  subscribeNewsletter(request: SubscribeNewsletterRequest): Observable<SubscribeNewsletterResponse> {
    return this.http.post<SubscribeNewsletterResponse>(`${this.api}/storefront/newsletter/subscribe`, request);
  }

  patchLivePrice(_evt: LiveVariantPrice): void {
    /* Product cards read overrides from CommerceRealtimeService. */
  }

  patchLiveStock(_evt: LiveVariantStock): void {
    /* Stock badges read overrides from CommerceRealtimeService. */
  }

  async invalidateStorefrontCaches(): Promise<void> {
    this.navigationStatus.set('idle');
    this.reloadNavigation().subscribe({ error: () => undefined });
  }

  invalidateNavigation(): void {
    this.navigationStatus.set('idle');
    this.reloadNavigation().subscribe({ error: () => undefined });
  }

  invalidateHomepage(): void {
    /* Homepage pages refetch via storefront revision bump in CommerceRealtimeService consumers if needed. */
  }

  submitContact(request: SubmitContactRequest): Observable<SubmitContactResponse> {
    return this.http.post<SubmitContactResponse>(`${this.api}/storefront/contact`, request);
  }
}