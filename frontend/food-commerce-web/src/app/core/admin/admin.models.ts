/** Mirrors `FoodCommerce.Application.Admin` DTOs. */

export interface AdminDashboard {
  readonly periodFrom: string;
  readonly periodTo: string;
  readonly totalOrders: number;
  readonly totalRevenueInr: number;
  readonly totalCustomers: number;
  readonly totalProducts: number;
  readonly pendingOrders: number;
  readonly lowStockVariantCount: number;
  readonly lowStockVariants: readonly AdminLowStockVariant[];
  readonly recentOrders: readonly AdminRecentOrder[];
  readonly bestsellers: readonly AdminBestseller[];
}

export interface AdminLowStockVariant {
  readonly variantId: string;
  readonly productId: string;
  readonly productName: string;
  readonly variantName: string;
  readonly sku: string;
  readonly quantityAvailable: number;
  readonly lowStockThreshold: number;
}

export interface AdminRecentOrder {
  readonly id: string;
  readonly orderNumber: string;
  readonly status: string;
  readonly paymentStatus: string;
  readonly grandTotal: number;
  readonly placedAtUtc: string;
}

export interface AdminBestseller {
  readonly productId: string;
  readonly name: string;
  readonly slug: string;
  readonly unitsSold: number;
}

export interface AdminCategoryListItem {
  readonly id: string;
  readonly name: string;
  readonly slug: string;
  readonly parentCategoryId: string | null;
  readonly parentName: string | null;
  readonly displayOrder: number;
  readonly isActive: boolean;
  readonly isVisible: boolean;
  readonly showInNavigation: boolean;
  readonly imageUrl: string | null;
}

export interface AdminCategoryImage {
  readonly id: string;
  readonly url: string;
  readonly altText: string;
  readonly width: number;
  readonly height: number;
  readonly displayOrder: number;
  readonly isPrimary: boolean;
  readonly isBanner: boolean;
}

export interface AdminCategoryDetail extends AdminCategoryListItem {
  readonly description: string | null;
  readonly bannerImageUrl: string | null;
  readonly seoTitle: string | null;
  readonly seoDescription: string | null;
  readonly seoKeywords: string | null;
  readonly images: readonly AdminCategoryImage[];
}

export interface UpsertAdminCategoryImageRequest {
  readonly id?: string | null;
  readonly url: string;
  readonly altText: string;
  readonly width: number;
  readonly height: number;
  readonly displayOrder: number;
  readonly isPrimary: boolean;
  readonly isBanner: boolean;
}

export interface UpsertAdminCategoryRequest {
  readonly name: string;
  readonly slug?: string | null;
  readonly description?: string | null;
  readonly parentCategoryId?: string | null;
  readonly displayOrder: number;
  readonly isActive: boolean;
  readonly isVisible: boolean;
  readonly showInNavigation: boolean;
  readonly imageUrl?: string | null;
  readonly bannerImageUrl?: string | null;
  readonly seoTitle?: string | null;
  readonly seoDescription?: string | null;
  readonly seoKeywords?: string | null;
  readonly images?: readonly UpsertAdminCategoryImageRequest[] | null;
}

export interface MediaUploadResult {
  readonly url: string;
  readonly blobName: string;
  readonly contentType: string;
  readonly sizeBytes: number;
}

export interface AdminProductListItem {
  readonly id: string;
  readonly name: string;
  readonly slug: string;
  readonly categoryName: string;
  readonly status: string;
  readonly isFeatured: boolean;
  readonly isBestseller: boolean;
  readonly defaultPrice: number;
  readonly inStock: boolean;
  readonly publishedAtUtc: string | null;
}

export interface AdminVariant {
  readonly id: string;
  readonly sku: string;
  readonly name: string;
  readonly packageSize: string | null;
  readonly netWeightGrams: number | null;
  readonly basePrice: number;
  readonly sellingPrice: number;
  readonly discountPrice: number | null;
  readonly isDefault: boolean;
  readonly isActive: boolean;
  readonly displayOrder: number;
  readonly priceVersion: number;
  readonly rowVersion: string;
  readonly inventory: AdminInventory | null;
}

export interface AdminInventory {
  readonly quantityOnHand: number;
  readonly quantityReserved: number;
  readonly lowStockThreshold: number;
  readonly trackInventory: boolean;
  readonly rowVersion: string;
}

export interface AdminProductDetail {
  readonly id: string;
  readonly name: string;
  readonly slug: string;
  readonly shortDescription: string | null;
  readonly description: string | null;
  readonly categoryId: string;
  readonly subcategoryId: string | null;
  readonly taxClassId: string | null;
  readonly status: string;
  readonly isFeatured: boolean;
  readonly isBestseller: boolean;
  readonly isNewArrival: boolean;
  readonly seoTitle: string | null;
  readonly seoDescription: string | null;
  readonly seoKeywords: string | null;
  readonly rowVersion: string;
  readonly variants: readonly AdminVariant[];
  readonly images: readonly { readonly id: string; readonly url: string; readonly altText: string; readonly width: number; readonly height: number; readonly displayOrder: number; readonly isPrimary: boolean; readonly variantId: string | null }[];
  readonly attributes: readonly { readonly attributeDefinitionId: string; readonly code: string; readonly name: string; readonly value: string }[];
}

export interface UpsertAdminProductRequest {
  readonly name: string;
  readonly slug?: string | null;
  readonly shortDescription?: string | null;
  readonly description?: string | null;
  readonly categoryId: string;
  readonly subcategoryId?: string | null;
  readonly taxClassId?: string | null;
  readonly status: string;
  readonly isFeatured: boolean;
  readonly isBestseller: boolean;
  readonly isNewArrival: boolean;
  readonly seoTitle?: string | null;
  readonly seoDescription?: string | null;
  readonly seoKeywords?: string | null;
  readonly rowVersion?: string | null;
  readonly variants: readonly {
    readonly id?: string | null;
    readonly sku: string;
    readonly name: string;
    readonly packageSize?: string | null;
    readonly netWeightGrams?: number | null;
    readonly basePrice: number;
    readonly sellingPrice: number;
    readonly discountPrice?: number | null;
    readonly isDefault: boolean;
    readonly isActive: boolean;
    readonly displayOrder: number;
    readonly rowVersion?: string | null;
    readonly inventory?: {
      readonly quantityOnHand: number;
      readonly quantityReserved: number;
      readonly lowStockThreshold: number;
      readonly trackInventory: boolean;
      readonly rowVersion: string;
    } | null;
  }[];
  readonly images: readonly {
    readonly id?: string | null;
    readonly url: string;
    readonly altText: string;
    readonly width: number;
    readonly height: number;
    readonly displayOrder: number;
    readonly isPrimary: boolean;
    readonly variantId?: string | null;
  }[];
  readonly attributes: readonly {
    readonly attributeDefinitionId: string;
    readonly code: string;
    readonly name: string;
    readonly value: string;
  }[];
}

export interface UpdateVariantPriceRequest {
  readonly basePrice: number;
  readonly sellingPrice: number;
  readonly discountPrice?: number | null;
  readonly reason?: string | null;
  readonly rowVersion: string;
}

export interface PriceHistoryEntry {
  readonly id: string;
  readonly oldSellingPrice: number;
  readonly newSellingPrice: number;
  readonly oldDiscountPrice: number | null;
  readonly newDiscountPrice: number | null;
  readonly priceVersion: number;
  readonly changedByUserId: string | null;
  readonly reason: string | null;
  readonly changedAtUtc: string;
}

export interface AdminBanner {
  readonly id: string;
  readonly placement: string;
  readonly title: string;
  readonly subtitle: string | null;
  readonly callToActionText: string | null;
  readonly linkUrl: string | null;
  readonly desktopImageUrl: string;
  readonly mobileImageUrl: string | null;
  readonly altText: string;
  readonly categoryId: string | null;
  readonly displayOrder: number;
  readonly startsAtUtc: string | null;
  readonly endsAtUtc: string | null;
  readonly isActive: boolean;
}

export interface UpsertAdminBannerRequest {
  readonly placement: string;
  readonly title: string;
  readonly subtitle?: string | null;
  readonly callToActionText?: string | null;
  readonly linkUrl?: string | null;
  readonly desktopImageUrl: string;
  readonly mobileImageUrl?: string | null;
  readonly altText: string;
  readonly categoryId?: string | null;
  readonly displayOrder: number;
  readonly startsAtUtc?: string | null;
  readonly endsAtUtc?: string | null;
  readonly isActive: boolean;
}