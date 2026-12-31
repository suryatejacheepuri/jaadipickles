import { cartGrandTotal, lineTaxAmount, roundMoney } from './staff-sale-totals';
import type { StaffCartLine } from './staff-counter.service';

describe('staff-sale-totals', () => {
  it('rounds tax like backend AwayFromZero', () => {
    expect(roundMoney(10.005)).toBe(10.01);
    expect(roundMoney(10.004)).toBe(10);
  });

  it('omits tax from offline counter grand total', () => {
    const lines: StaffCartLine[] = [
      {
        variantId: 'a',
        productName: 'Pickle',
        variantName: '500 g',
        packLabel: '500 g',
        imageUrl: null,
        unitPrice: 200,
        taxRatePercent: 5,
        trackInventory: true,
        quantityOnHand: 10,
        quantity: 2,
      },
    ];
    expect(lineTaxAmount(lines[0])).toBe(0);
    expect(cartGrandTotal(lines)).toBe(400);
  });
});