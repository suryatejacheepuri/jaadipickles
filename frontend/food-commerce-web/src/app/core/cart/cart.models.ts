/** Mirrors `FoodCommerce.Application.ShoppingCart` DTOs. */

export interface CartIssue {
  readonly code: string;
  readonly message: string;
  readonly itemId: string | null;
  readonly variantId: string | null;
}

export interface CartLine {
  readonly id: string;
  readonly variantId: string;
  readonly productId: string;
  readonly productSlug: string;
  readonly productName: string;
  readonly variantName: string;
  readonly sku: string;
  readonly imageUrl: string | null;
  readonly quantity: number;
  readonly maxQuantity: number;
  readonly unitPrice: number;
  readonly compareAtPrice: number | null;
  readonly priceVersion: number;
  readonly lastSeenUnitPrice: number;
  readonly lastSeenPriceVersion: number;
  readonly priceChanged: boolean;
  readonly available: boolean;
  readonly inStock: boolean;
  readonly lineSubtotal: number;
  readonly lineDiscount: number;
  readonly lineTax: number;
  readonly lineTotal: number;
}

export interface CartTotals {
  readonly subtotal: number;
  readonly discountTotal: number;
  readonly taxTotal: number;
  readonly deliveryTotal: number;
  readonly grandTotal: number;
  readonly currency: string;
  readonly couponCode: string | null;
  readonly freeDelivery: boolean;
}

export interface Cart {
  readonly id: string;
  readonly rowVersion: string;
  readonly lines: readonly CartLine[];
  readonly totals: CartTotals;
  readonly issues: readonly CartIssue[];
  readonly itemCount: number;
  /** Present for guest carts when cookies are blocked (e.g. iOS Safari). */
  readonly guestSessionId?: string | null;
}