import { canIncreaseCartQuantity, cartQuantityCap, clampCartQuantity } from './staff-cart-stock';

describe('staff-cart-stock', () => {
  it('caps quantity when inventory is tracked', () => {
    expect(cartQuantityCap(true, 3)).toBe(3);
    expect(cartQuantityCap(false, 3)).toBeNull();
  });

  it('blocks increases beyond on-hand stock', () => {
    const variant = { trackInventory: true, quantityOnHand: 2, inStock: true };
    expect(canIncreaseCartQuantity(1, variant)).toBe(true);
    expect(canIncreaseCartQuantity(2, variant)).toBe(false);
  });

  it('clamps cart lines after catalog refresh', () => {
    expect(clampCartQuantity(5, { trackInventory: true, quantityOnHand: 3 })).toBe(3);
    expect(clampCartQuantity(5, { trackInventory: false, quantityOnHand: 0 })).toBe(5);
  });
});