import { AdminProductDetail, UpsertAdminProductRequest } from './admin.models';

export type VariantUpsert = UpsertAdminProductRequest['variants'][number];

/** Standard pack sizes offered as quick-add presets (grams). */
export const STANDARD_PACK_GRAMS = [200, 300, 500, 1000] as const;

export function ensureExactlyOneDefault<T extends { isDefault: boolean }>(variants: readonly T[]): T[] {
  if (variants.length === 0) {
    return [];
  }

  const defaultCount = variants.filter((v) => v.isDefault).length;
  if (defaultCount === 1) {
    return [...variants];
  }

  const pickIndex = variants.findIndex((v) => v.isDefault);
  const index = pickIndex >= 0 ? pickIndex : 0;
  return variants.map((v, i) => ({ ...v, isDefault: i === index }));
}

export function mapAdminVariantToUpsert(v: AdminProductDetail['variants'][number]): VariantUpsert {
  return {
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
  };
}

export function variantFromGrams(
  skuPrefix: string,
  grams: number,
  sellingPrice: number,
  options?: { isDefault?: boolean; displayOrder?: number },
): VariantUpsert {
  const base = skuPrefix.trim().toUpperCase().replace(/\s+/g, '-');
  return {
    sku: `${base}-${grams}G`,
    name: `${grams} g`,
    packageSize: `${grams} g jar`,
    netWeightGrams: grams,
    basePrice: sellingPrice,
    sellingPrice: sellingPrice,
    discountPrice: null,
    isDefault: options?.isDefault ?? false,
    isActive: true,
    displayOrder: options?.displayOrder ?? 0,
    inventory: {
      quantityOnHand: 0,
      quantityReserved: 0,
      lowStockThreshold: 5,
      trackInventory: false,
      rowVersion: '',
    },
  };
}