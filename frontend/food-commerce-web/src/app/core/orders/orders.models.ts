import { CartTotals } from '../cart/cart.models';
import { CheckoutOrderLine, ShippingAddress } from '../checkout/checkout.models';

export interface OrderListItem {
  readonly orderId: string;
  readonly orderNumber: string;
  readonly status: string;
  readonly paymentStatus: string;
  readonly grandTotal: number;
  readonly currency: string;
  readonly itemCount: number;
  readonly placedAtUtc: string;
  readonly estimatedDeliveryDate: string | null;
}

export interface OrderListPage {
  readonly items: readonly OrderListItem[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
}

export interface AdminOrderListItem extends OrderListItem {
  readonly customerName: string;
  readonly customerEmail: string;
  readonly customerMobile: string;
  readonly channel: string;
  readonly offlineCashAmount: number | null;
  readonly offlineUpiAmount: number | null;
  readonly servedByName: string | null;
}

export interface AdminOrderListPage {
  readonly items: readonly AdminOrderListItem[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
}

export interface OrderRefund {
  readonly id: string;
  readonly amount: number;
  readonly status: string;
  readonly reason: string;
  readonly processedAtUtc: string | null;
}

export interface OrderStatusEvent {
  readonly fromStatus: string | null;
  readonly toStatus: string;
  readonly note: string | null;
  readonly changedAtUtc: string;
}

export interface OrderSummary {
  readonly orderId: string;
  readonly orderNumber: string;
  readonly status: string;
  readonly paymentStatus: string;
  readonly totals: CartTotals;
  readonly lines: readonly CheckoutOrderLine[];
  readonly shippingAddress: ShippingAddress;
  readonly placedAtUtc: string;
  readonly estimatedDeliveryDate: string | null;
  readonly carrier: string | null;
  readonly trackingNumber: string | null;
  readonly trackingUrl: string | null;
  readonly deliveredAtUtc: string | null;
  readonly cancelledAtUtc: string | null;
  readonly cancellationReason: string | null;
}

export interface OrderDetail {
  readonly summary: OrderSummary;
  readonly customerNote: string | null;
  readonly paidAtUtc: string | null;
  readonly refunds: readonly OrderRefund[];
  readonly timeline: readonly OrderStatusEvent[];
  readonly canCancel: boolean;
}

export interface AdminOrderDetail {
  readonly order: OrderDetail;
  readonly customerName: string;
  readonly customerEmail: string;
  readonly customerMobile: string;
  readonly rowVersion: string;
}

export interface OrderListQuery {
  search?: string;
  status?: string;
  paymentStatus?: string;
  page?: number;
  pageSize?: number;
}