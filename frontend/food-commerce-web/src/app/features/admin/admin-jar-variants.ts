const JAR_GRAMS = [250, 300, 500, 1000] as const;

export type JarVariantDraft = {
  readonly sku: string;
  readonly name: string;
  readonly packageSize: string;
  readonly netWeightGrams: number;
  readonly basePrice: number;
  readonly sellingPrice: number;
  readonly discountPrice: null;
  readonly isDefault: boolean;
  readonly isActive: boolean;
  readonly displayOrder: number;
};

/** Standard jar pack sizes for pickles and podis. */
export function standardJarVariants(skuPrefix: string, sellingPrice: number): readonly JarVariantDraft[] {
  const base = skuPrefix.trim().toUpperCase().replace(/\s+/g, '-');
  return JAR_GRAMS.map((grams, index) => ({
    sku: `${base}-${grams}G`,
    name: `${grams} g`,
    packageSize: `${grams} g jar`,
    netWeightGrams: grams,
    basePrice: sellingPrice,
    sellingPrice: sellingPrice,
    discountPrice: null,
    isDefault: index === 0,
    isActive: true,
    displayOrder: index,
  }));
}

export function hasStandardJarSizes(existingSkus: readonly string[]): boolean {
  const normalized = new Set(existingSkus.map((s) => s.toUpperCase()));
  return JAR_GRAMS.every((g) => [...normalized].some((sku) => sku.endsWith(`-${g}G`)));
}