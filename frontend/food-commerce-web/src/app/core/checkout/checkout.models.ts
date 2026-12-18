import { Cart, CartTotals } from '../cart/cart.models';

export interface Address {
  readonly id: string;
  readonly label: string;
  readonly fullName: string;
  readonly mobileNumber: string;
  readonly line1: string;
  readonly line2: string | null;
  readonly landmark: string | null;
  readonly city: string;
  readonly state: string;
  readonly postalCode: string;
  readonly countryCode: string;
  readonly isDefault: boolean;
}

export interface UpsertAddress {
  label: string;
  fullName: string;
  mobileNumber: string;
  line1: string;
  line2: string;
  landmark: string;
  city: string;
  state: string;
  postalCode: string;
  countryCode: string;
  isDefault: boolean;
}

export interface CheckoutPreview {
  readonly cart: Cart;
  readonly savedAddresses: readonly Address[];
  readonly customerName: string;
  readonly customerEmail: string;
  readonly customerMobile: string;
}

export interface ShippingAddress {
  readonly fullName: string;
  readonly mobileNumber: string;
  readonly line1: string;
  readonly line2: string | null;
  readonly landmark: string | null;
  readonly city: string;
  readonly state: string;
  readonly postalCode: string;
  readonly countryCode: string;
}

export interface CheckoutOrderLine {
  readonly productName: string;
  readonly variantName: string;
  readonly sku: string;
  readonly imageUrl: string | null;
  readonly quantity: number;
  readonly unitPrice: number;
  readonly lineTotal: number;
}

export interface CheckoutOrderSummary {
  readonly orderId: string;
  readonly orderNumber: string;
  readonly status: string;
  readonly paymentStatus: string;
  readonly totals: CartTotals;
  readonly lines: readonly CheckoutOrderLine[];
  readonly shippingAddress: ShippingAddress;
  readonly placedAtUtc: string;
  readonly estimatedDeliveryDate?: string | null;
  readonly carrier?: string | null;
  readonly trackingNumber?: string | null;
  readonly trackingUrl?: string | null;
  readonly deliveredAtUtc?: string | null;
  readonly cancelledAtUtc?: string | null;
  readonly cancellationReason?: string | null;
}

export interface CheckoutSession {
  readonly orderId: string;
  readonly orderNumber: string;
  readonly paymentId: string;
  readonly attemptNumber: number;
  readonly checkoutMode: string;
  readonly razorpayKeyId: string;
  readonly razorpayOrderId: string;
  readonly amountPaise: number;
  readonly currency: string;
  readonly customerName: string;
  readonly customerEmail: string;
  readonly customerMobile: string;
  readonly order: CheckoutOrderSummary;
}

export interface PaymentStatus {
  readonly orderId: string;
  readonly orderNumber: string;
  readonly orderStatus: string;
  readonly paymentStatus: string;
  readonly paymentAttemptStatus: string | null;
  readonly paid: boolean;
  readonly canRetry: boolean;
  readonly order: CheckoutOrderSummary | null;
}