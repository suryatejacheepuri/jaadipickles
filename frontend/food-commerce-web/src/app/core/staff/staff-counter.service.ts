import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api';

export type OfflinePaymentMode = 'Cash' | 'Upi' | 'Mixed';

export interface StaffCatalogVariant {
  readonly variantId: string;
  readonly name: string;
  readonly sku: string;
  readonly netWeightGrams: number | null;
  readonly unitPrice: number;
  readonly taxRatePercent: number;
  readonly trackInventory: boolean;
  readonly quantityOnHand: number;
  readonly inStock: boolean;
}

export interface StaffCatalogProduct {
  readonly productId: string;
  readonly name: string;
  readonly slug: string;
  readonly categoryName: string;
  readonly imageUrl: string | null;
  readonly variants: readonly StaffCatalogVariant[];
}

export interface StaffCartLine {
  readonly variantId: string;
  readonly productName: string;
  readonly variantName: string;
  readonly packLabel: string;
  readonly imageUrl: string | null;
  readonly unitPrice: number;
  readonly taxRatePercent: number;
  readonly trackInventory: boolean;
  readonly quantityOnHand: number;
  quantity: number;
}

export interface RecordStaffSaleRequest {
  readonly idempotencyKey: string;
  readonly customerName: string;
  readonly customerMobile: string;
  readonly lines: readonly { variantId: string; quantity: number }[];
  readonly paymentMode: number;
  readonly cashAmount: number | null;
  readonly upiAmount: number | null;
  readonly note: string | null;
}

export interface StaffCustomerLookup {
  readonly fullName: string;
  readonly mobileNumber: string;
  readonly source: string;
}

export interface StaffSaleResult {
  readonly orderId: string;
  readonly orderNumber: string;
  readonly grandTotal: number;
  readonly cashAmount: number;
  readonly upiAmount: number;
  readonly placedAtUtc: string;
}

@Injectable({ providedIn: 'root' })
export class StaffCounterService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(API_BASE_URL);

  lookupCustomer(mobile: string): Promise<StaffCustomerLookup> {
    return firstValueFrom(
      this.http.get<StaffCustomerLookup>(`${this.api}/staff/customers/lookup`, {
        params: { mobile: mobile.trim() },
      }),
    );
  }

  catalog(search?: string): Promise<readonly StaffCatalogProduct[]> {
    const params = search?.trim() ? { q: search.trim() } : undefined;
    return firstValueFrom(this.http.get<readonly StaffCatalogProduct[]>(`${this.api}/staff/catalog`, { params }));
  }

  recordSale(body: RecordStaffSaleRequest): Promise<StaffSaleResult> {
    return firstValueFrom(this.http.post<StaffSaleResult>(`${this.api}/staff/sales`, body));
  }
}