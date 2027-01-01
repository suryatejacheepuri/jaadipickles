import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../api/api';
import {
  AdminBanner,
  AdminCategoryDetail,
  AdminCategoryListItem,
  AdminDashboard,
  AdminProductDetail,
  AdminProductListItem,
  PriceHistoryEntry,
  UpdateVariantPriceRequest,
  UpsertAdminBannerRequest,
  UpsertAdminCategoryRequest,
  UpsertAdminProductRequest,
} from './admin.models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(API_BASE_URL);

  private url(path: string): string {
    return `${this.api}/admin/catalog/${path}`;
  }

  getDashboard(from: string, to: string): Observable<AdminDashboard> {
    const params = new HttpParams().set('from', from).set('to', to);
    return this.http.get<AdminDashboard>(this.url('dashboard'), { params });
  }

  listCategories(): Observable<readonly AdminCategoryListItem[]> {
    return this.http.get<readonly AdminCategoryListItem[]>(this.url('categories'));
  }

  createCategory(body: UpsertAdminCategoryRequest): Observable<AdminCategoryDetail> {
    return this.http.post<AdminCategoryDetail>(this.url('categories'), body);
  }

  updateCategory(id: string, body: UpsertAdminCategoryRequest): Observable<AdminCategoryDetail> {
    return this.http.put<AdminCategoryDetail>(this.url(`categories/${id}`), body);
  }

  deactivateCategory(id: string): Observable<void> {
    return this.http.post<void>(this.url(`categories/${id}/deactivate`), null);
  }

  getCategory(id: string): Observable<AdminCategoryDetail> {
    return this.http.get<AdminCategoryDetail>(this.url(`categories/${id}`));
  }

  uploadCatalogImage(file: File): Observable<{ readonly url: string; readonly blobName: string; readonly contentType: string; readonly sizeBytes: number }> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<{ readonly url: string; readonly blobName: string; readonly contentType: string; readonly sizeBytes: number }>(
      this.url('media/upload'),
      form,
    );
  }

  listProducts(): Observable<readonly AdminProductListItem[]> {
    return this.http.get<readonly AdminProductListItem[]>(this.url('products'));
  }

  downloadProductInventoryExport(): Observable<Blob> {
    return this.http.get(this.url('products/inventory-export'), { responseType: 'blob' });
  }

  getProduct(id: string): Observable<AdminProductDetail> {
    return this.http.get<AdminProductDetail>(this.url(`products/${id}`));
  }

  createProduct(body: UpsertAdminProductRequest): Observable<AdminProductDetail> {
    return this.http.post<AdminProductDetail>(this.url('products'), body);
  }

  updateProduct(id: string, body: UpsertAdminProductRequest): Observable<AdminProductDetail> {
    return this.http.put<AdminProductDetail>(this.url(`products/${id}`), body);
  }

  archiveProduct(id: string): Observable<void> {
    return this.http.post<void>(this.url(`products/${id}/archive`), null);
  }

  updateVariantPrice(variantId: string, body: UpdateVariantPriceRequest): Observable<{ readonly priceVersion: number; readonly effectivePrice: number }> {
    return this.http.put<{ readonly priceVersion: number; readonly effectivePrice: number }>(this.url(`variants/${variantId}/price`), body);
  }

  getPriceHistory(variantId: string): Observable<readonly PriceHistoryEntry[]> {
    return this.http.get<readonly PriceHistoryEntry[]>(this.url(`variants/${variantId}/price-history`));
  }

  adjustInventory(
    variantId: string,
    body: { readonly quantityOnHand: number; readonly lowStockThreshold: number; readonly trackInventory: boolean; readonly reason?: string; readonly rowVersion: string },
  ): Observable<unknown> {
    return this.http.put(this.url(`variants/${variantId}/inventory`), body);
  }

  listBanners(): Observable<readonly AdminBanner[]> {
    return this.http.get<readonly AdminBanner[]>(this.url('banners'));
  }

  createBanner(body: UpsertAdminBannerRequest): Observable<AdminBanner> {
    return this.http.post<AdminBanner>(this.url('banners'), body);
  }

  updateBanner(id: string, body: UpsertAdminBannerRequest): Observable<AdminBanner> {
    return this.http.put<AdminBanner>(this.url(`banners/${id}`), body);
  }

  deleteBanner(id: string): Observable<void> {
    return this.http.delete<void>(this.url(`banners/${id}`));
  }
}