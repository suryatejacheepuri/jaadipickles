import { AdminProductDetail, UpsertAdminProductRequest } from './admin.models';
import { ensureExactlyOneDefault, mapAdminVariantToUpsert } from './admin-product-variants';

/** Builds an API upsert body from a loaded admin product detail snapshot. */
export function toUpsertProductRequest(
  detail: AdminProductDetail,
  overrides: Partial<UpsertAdminProductRequest> = {},
): UpsertAdminProductRequest {
  const merged: UpsertAdminProductRequest = {
    name: detail.name,
    slug: detail.slug,
    shortDescription: detail.shortDescription,
    description: detail.description,
    categoryId: detail.categoryId,
    subcategoryId: detail.subcategoryId,
    taxClassId: detail.taxClassId,
    status: detail.status,
    isFeatured: detail.isFeatured,
    isBestseller: detail.isBestseller,
    isNewArrival: detail.isNewArrival,
    seoTitle: detail.seoTitle,
    seoDescription: detail.seoDescription,
    seoKeywords: detail.seoKeywords,
    rowVersion: detail.rowVersion,
    variants: ensureExactlyOneDefault(detail.variants.map(mapAdminVariantToUpsert)),
    images: detail.images.map((i) => ({
      id: i.id,
      url: i.url,
      altText: i.altText,
      width: i.width,
      height: i.height,
      displayOrder: i.displayOrder,
      isPrimary: i.isPrimary,
      variantId: i.variantId,
    })),
    attributes: detail.attributes.map((a) => ({
      attributeDefinitionId: a.attributeDefinitionId,
      code: a.code,
      name: a.name,
      value: a.value,
    })),
    ...overrides,
  };

  return {
    ...merged,
    variants: ensureExactlyOneDefault(merged.variants),
  };
}