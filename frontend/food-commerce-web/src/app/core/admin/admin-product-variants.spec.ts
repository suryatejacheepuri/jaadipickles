import { describe, expect, it } from 'vitest';
import { ensureExactlyOneDefault } from './admin-product-variants';

describe('ensureExactlyOneDefault', () => {
  it('keeps a single default', () => {
    const v = [
      { sku: 'a', isDefault: false },
      { sku: 'b', isDefault: true },
    ];
    expect(ensureExactlyOneDefault(v).find((x) => x.isDefault)?.sku).toBe('b');
  });

  it('fixes multiple defaults', () => {
    const v = [
      { sku: 'a', isDefault: true },
      { sku: 'b', isDefault: true },
    ];
    const out = ensureExactlyOneDefault(v);
    expect(out.filter((x) => x.isDefault)).toHaveLength(1);
    expect(out[0].isDefault).toBe(true);
  });

  it('picks the first variant when none is default', () => {
    const v = [
      { sku: 'a', isDefault: false },
      { sku: 'b', isDefault: false },
    ];
    const out = ensureExactlyOneDefault(v);
    expect(out[0].isDefault).toBe(true);
    expect(out[1].isDefault).toBe(false);
  });
});