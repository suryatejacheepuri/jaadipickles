import { STANDARD_PACK_GRAMS, variantFromGrams } from '../../core/admin/admin-product-variants';

export type JarVariantDraft = ReturnType<typeof variantFromGrams>;

/** Standard jar pack sizes for pickles and podis. */
export function standardJarVariants(skuPrefix: string, sellingPrice: number): readonly JarVariantDraft[] {
  return STANDARD_PACK_GRAMS.map((grams, index) =>
    variantFromGrams(skuPrefix, grams, sellingPrice, {
      isDefault: index === 0,
      displayOrder: index,
    }),
  );
}

export function hasStandardJarSizes(existingSkus: readonly string[]): boolean {
  const normalized = new Set(existingSkus.map((s) => s.toUpperCase()));
  return STANDARD_PACK_GRAMS.every((g) => [...normalized].some((sku) => sku.endsWith(`-${g}G`)));
}