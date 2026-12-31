import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api';
import {
  AdminOrderDetail,
  AdminOrderListPage,
  OrderDetail,
  OrderListPage,
  OrderListQuery,
} from './orders.models';

@Injectable({ providedIn: 'root' })
export class OrdersService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(API_BASE_URL);

  listMyOrders(query: OrderListQuery = {}): Promise<OrderListPage> {
    return firstValueFrom(this.http.get<OrderListPage>(`${this.api}/account/orders`, { params: this.params(query) }));
  }

  getMyOrder(orderId: string): Promise<OrderDetail> {
    return firstValueFrom(this.http.get<OrderDetail>(`${this.api}/account/orders/${orderId}`));
  }

  cancelMyOrder(orderId: string, reason: string): Promise<OrderDetail> {
    return firstValueFrom(
      this.http.post<OrderDetail>(`${this.api}/account/orders/${orderId}/cancel`, { reason }),
    );
  }

  listAdminOrders(query: OrderListQuery = {}): Promise<AdminOrderListPage> {
    return firstValueFrom(this.http.get<AdminOrderListPage>(`${this.api}/admin/orders`, { params: this.params(query) }));
  }

  downloadAdminOrdersExport(): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.api}/admin/orders/export`, { responseType: 'blob' }));
  }

  getAdminOrder(orderId: string): Promise<AdminOrderDetail> {
    return firstValueFrom(this.http.get<AdminOrderDetail>(`${this.api}/admin/orders/${orderId}`));
  }

  updateFulfilment(
    orderId: string,
    body: {
      status: string;
      note?: string;
      carrier?: string;
      trackingNumber?: string;
      trackingUrl?: string;
      estimatedDeliveryDate?: string;
      rowVersion: string;
    },
  ): Promise<AdminOrderDetail> {
    return firstValueFrom(this.http.put<AdminOrderDetail>(`${this.api}/admin/orders/${orderId}/fulfilment`, body));
  }

  cancelAdminOrder(orderId: string, reason: string): Promise<AdminOrderDetail> {
    return firstValueFrom(
      this.http.post<AdminOrderDetail>(`${this.api}/admin/orders/${orderId}/cancel`, { reason }),
    );
  }

  refundOrder(
    orderId: string,
    body: { amount: number; reason: string; idempotencyKey: string },
  ): Promise<{ id: string; amount: number; status: string }> {
    return firstValueFrom(
      this.http.post<{ id: string; amount: number; status: string }>(
        `${this.api}/admin/orders/${orderId}/refunds`,
        body,
      ),
    );
  }

  private params(query: OrderListQuery): HttpParams {
    let p = new HttpParams();
    if (query.search) {
      p = p.set('search', query.search);
    }
    if (query.status) {
      p = p.set('status', query.status);
    }
    if (query.paymentStatus) {
      p = p.set('paymentStatus', query.paymentStatus);
    }
    if (query.page) {
      p = p.set('page', String(query.page));
    }
    if (query.pageSize) {
      p = p.set('pageSize', String(query.pageSize));
    }
    return p;
  }
}