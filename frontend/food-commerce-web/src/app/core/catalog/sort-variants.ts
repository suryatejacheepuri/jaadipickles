/** Sort pack sizes smallest → largest (200 g before 1 kg). Falls back to displayOrder, then name. */
export function sortVariantsByPackSize<
  T extends { netWeightGrams?: number | null; displayOrder?: number; name?: string; sku?: string },
>(variants: readonly T[]): T[] {
  return [...variants].sort((a, b) => {
    const ga = packSortKey(a);
    const gb = packSortKey(b);
    if (ga !== gb) {
      return ga - gb;
    }
    const orderDiff = (a.displayOrder ?? 0) - (b.displayOrder ?? 0);
    if (orderDiff !== 0) {
      return orderDiff;
    }
    return (a.name ?? '').localeCompare(b.name ?? '');
  });
}

function packSortKey(v: { netWeightGrams?: number | null; name?: string; sku?: string }): number {
  if (v.netWeightGrams != null && v.netWeightGrams > 0) {
    return v.netWeightGrams;
  }
  const parsed = parseGramsFromName(v.name) ?? parseGramsFromSku(v.sku);
  return parsed ?? 999_999;
}

function parseGramsFromSku(sku?: string): number | null {
  if (!sku) {
    return null;
  }
  const match = /-(\d+)G$/i.exec(sku);
  return match ? Number.parseInt(match[1], 10) : null;
}

function parseGramsFromName(name?: string): number | null {
  if (!name) {
    return null;
  }
  const match = /(\d+)\s*g\b/i.exec(name);
  return match ? Number.parseInt(match[1], 10) : null;
}