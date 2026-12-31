import type { StaffCartLine, StaffCatalogVariant } from './staff-counter.service';

/** Max units allowed in the cart when inventory is tracked; otherwise no cap. */
export function cartQuantityCap(
  trackInventory: boolean,
  quantityOnHand: number,
): number | null {
  return trackInventory ? Math.max(0, quantityOnHand) : null;
}

export function canIncreaseCartQuantity(
  currentQty: number,
  variant: Pick<StaffCatalogVariant, 'trackInventory' | 'quantityOnHand' | 'inStock'>,
): boolean {
  if (!variant.inStock) {
    return false;
  }

  const cap = cartQuantityCap(variant.trackInventory, variant.quantityOnHand);
  return cap === null || currentQty < cap;
}

export function clampCartQuantity(
  quantity: number,
  line: Pick<StaffCartLine, 'trackInventory' | 'quantityOnHand'>,
): number {
  const cap = cartQuantityCap(line.trackInventory, line.quantityOnHand);
  if (cap === null) {
    return Math.max(0, quantity);
  }

  return Math.min(Math.max(0, quantity), cap);
}