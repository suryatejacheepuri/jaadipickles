import { describe, expect, it } from 'vitest';
import { sortVariantsByPackSize } from './sort-variants';

describe('sortVariantsByPackSize', () => {
  it('orders by net weight ascending', () => {
    const input = [
      { name: '500 g', netWeightGrams: 500, displayOrder: 2 },
      { name: '300 g', netWeightGrams: 300, displayOrder: 0 },
      { name: '1000 g', netWeightGrams: 1000, displayOrder: 1 },
    ];
    expect(sortVariantsByPackSize(input).map((v) => v.netWeightGrams)).toEqual([300, 500, 1000]);
  });

  it('parses grams from SKU when weight missing', () => {
    const input = [
      { name: 'Large', sku: 'MANGO-1000G', displayOrder: 0 },
      { name: 'Small', sku: 'MANGO-200G', displayOrder: 1 },
    ];
    expect(sortVariantsByPackSize(input).map((v) => v.sku)).toEqual(['MANGO-200G', 'MANGO-1000G']);
  });
});