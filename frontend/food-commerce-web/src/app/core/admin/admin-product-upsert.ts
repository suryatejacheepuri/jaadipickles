import { AdminProductDetail, UpsertAdminProductRequest } from './admin.models';

/** Builds an API upsert body from a loaded admin product detail snapshot. */
export function toUpsertProductRequest(
  detail: AdminProductDetail,
  overrides: Partial<UpsertAdminProductRequest> = {},
): UpsertAdminProductRequest {
  return {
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
    variants: detail.variants.map((v) => ({
      id: v.id,
      sku: v.sku,
      name: v.name,
      packageSize: v.packageSize,
      netWeightGrams: v.netWeightGrams,
      basePrice: v.basePrice,
      sellingPrice: v.sellingPrice,
      discountPrice: v.discountPrice,
      isDefault: v.isDefault,
      isActive: v.isActive,
      displayOrder: v.displayOrder,
      rowVersion: v.rowVersion,
      inventory: v.inventory
        ? {
            quantityOnHand: v.inventory.quantityOnHand,
            quantityReserved: v.inventory.quantityReserved,
            lowStockThreshold: v.inventory.lowStockThreshold,
            trackInventory: v.inventory.trackInventory,
            rowVersion: v.inventory.rowVersion,
          }
        : null,
    })),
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
}