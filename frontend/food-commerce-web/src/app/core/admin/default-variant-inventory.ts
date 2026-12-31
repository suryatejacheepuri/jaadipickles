import { UpsertAdminProductRequest } from './admin.models';

export type VariantInventoryUpsert = NonNullable<
  UpsertAdminProductRequest['variants'][number]['inventory']
>;

export function defaultVariantInventory(
  partial?: Partial<VariantInventoryUpsert> | null,
): VariantInventoryUpsert {
  return {
    quantityOnHand: partial?.quantityOnHand ?? 0,
    quantityReserved: partial?.quantityReserved ?? 0,
    lowStockThreshold: partial?.lowStockThreshold ?? 5,
    trackInventory: partial?.trackInventory ?? false,
    rowVersion: partial?.rowVersion ?? '',
  };
}