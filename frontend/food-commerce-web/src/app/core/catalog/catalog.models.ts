/** Mirrors `FoodCommerce.Application.Catalog` DTOs (JSON camelCase). */

export interface NavigationItem {
  readonly id: string;
  readonly name: string;
  readonly slug: string;
  readonly imageUrl: string | null;
  readonly children: readonly NavigationItem[];
}

export interface Banner {
  readonly id: string;
  readonly title: string;
  readonly subtitle: string | null;
  readonly callToActionText: string | null;
  readonly linkUrl: string | null;
  readonly desktopImageUrl: string;
  readonly mobileImageUrl: string | null;
  readonly altText: string;
}

export interface FeaturedCategory {
  readonly id: string;
  readonly name: string;
  readonly slug: string;
  readonly imageUrl: string | null;
  readonly description: string | null;
}

export interface ProductCard {
  readonly id: string;
  readonly defaultVariantId: string;
  readonly name: string;
  readonly slug: string;
  readonly shortDescription: string | null;
  readonly categoryName: string;
  readonly categorySlug: string;
  readonly imageUrl: string | null;
  readonly imageAlt: string | null;
  readonly price: number;
  readonly compareAtPrice: number | null;
  readonly currency: string;
  readonly priceVersion: number;
  readonly inStock: boolean;
  readonly isBestseller: boolean;
  readonly isNewArrival: boolean;
  readonly isFeatured: boolean;
}

export interface BrandStory {
  readonly eyebrow: string;
  readonly heading: string;
  readonly body: string;
  readonly imageUrl: string | null;
  readonly imageAlt: string;
}

export interface Testimonial {
  readonly quote: string;
  readonly author: string;
  readonly location: string | null;
}

export interface Homepage {
  readonly heroBanners: readonly Banner[];
  readonly promoBanners: readonly Banner[];
  readonly featuredCategories: readonly FeaturedCategory[];
  readonly bestsellers: readonly ProductCard[];
  readonly newArrivals: readonly ProductCard[];
  readonly trending: readonly ProductCard[];
  readonly recommended: readonly ProductCard[];
  readonly specialOffers: readonly ProductCard[];
  readonly regionalCollections: readonly FeaturedCategory[];
  readonly brandStory: BrandStory;
  readonly testimonials: readonly Testimonial[];
}

export interface CategoryPage {
  readonly id: string;
  readonly name: string;
  readonly slug: string;
  readonly description: string | null;
  readonly imageUrl: string | null;
  readonly bannerImageUrl: string | null;
  readonly seoTitle: string | null;
  readonly seoDescription: string | null;
  readonly seoKeywords: string | null;
}

export type ProductSort = 'newest' | 'price_asc' | 'price_desc' | 'name';

export interface ProductListParams {
  readonly q?: string | null;
  readonly categorySlug?: string | null;
  readonly minPrice?: number | null;
  readonly maxPrice?: number | null;
  readonly sort?: ProductSort;
  readonly cursor?: string | null;
  readonly pageSize?: number;
  readonly inStockOnly?: boolean;
}

export interface ProductListPage {
  readonly items: readonly ProductCard[];
  readonly nextCursor: string | null;
  readonly pageSize: number;
}

export interface SubscribeNewsletterRequest {
  readonly email: string;
}

export interface SubscribeNewsletterResponse {
  readonly subscribed: boolean;
}

export interface ProductVariantDetail {
  readonly id: string;
  readonly sku: string;
  readonly name: string;
  readonly packageSize: string | null;
  readonly netWeightGrams: number | null;
  readonly basePrice: number;
  readonly sellingPrice: number;
  readonly discountPrice: number | null;
  readonly effectivePrice: number;
  readonly currency: string;
  readonly inStock: boolean;
  readonly quantityAvailable: number;
  readonly isDefault: boolean;
  readonly priceVersion: number;
}

export interface ProductAttribute {
  readonly code: string;
  readonly name: string;
  readonly group: string | null;
  readonly dataType: string;
  readonly unit: string | null;
  readonly value: string;
  readonly displayOrder: number;
}

export interface ProductImage {
  readonly id: string;
  readonly url: string;
  readonly altText: string;
  readonly width: number;
  readonly height: number;
  readonly displayOrder: number;
  readonly isPrimary: boolean;
  readonly variantId: string | null;
}

export interface ProductDetail {
  readonly id: string;
  readonly name: string;
  readonly slug: string;
  readonly shortDescription: string | null;
  readonly description: string | null;
  readonly categoryName: string;
  readonly categorySlug: string;
  readonly subcategoryName: string | null;
  readonly subcategorySlug: string | null;
  readonly images: readonly ProductImage[];
  readonly variants: readonly ProductVariantDetail[];
  readonly attributes: readonly ProductAttribute[];
  readonly isBestseller: boolean;
  readonly isNewArrival: boolean;
  readonly isFeatured: boolean;
  readonly seoTitle: string | null;
  readonly seoDescription: string | null;
  readonly seoKeywords: string | null;
}

export interface SubmitContactRequest {
  readonly name: string;
  readonly email: string;
  readonly message: string;
}

export interface SubmitContactResponse {
  readonly id: string;
  readonly received: boolean;
}