import type { StaffCartLine } from './staff-counter.service';

/** Matches backend MidpointRounding.AwayFromZero at 2 decimal places for tax lines. */
export function roundMoney(value: number): number {
  if (!Number.isFinite(value)) {
    return 0;
  }

  const scaled = value * 100;
  const rounded = scaled >= 0 ? Math.floor(scaled + 0.5) : Math.ceil(scaled - 0.5);
  return rounded / 100;
}

export function lineSubtotal(line: StaffCartLine): number {
  return line.unitPrice * line.quantity;
}

export function lineTaxAmount(line: StaffCartLine): number {
  return roundMoney((lineSubtotal(line) * line.taxRatePercent) / 100);
}

export function lineGrandTotal(line: StaffCartLine): number {
  return roundMoney(lineSubtotal(line) + lineTaxAmount(line));
}

export function cartGrandTotal(lines: readonly StaffCartLine[]): number {
  return roundMoney(lines.reduce((sum, line) => sum + lineGrandTotal(line), 0));
}

export function cartSubtotal(lines: readonly StaffCartLine[]): number {
  return roundMoney(lines.reduce((sum, line) => sum + lineSubtotal(line), 0));
}

export function cartTaxTotal(lines: readonly StaffCartLine[]): number {
  return roundMoney(lines.reduce((sum, line) => sum + lineTaxAmount(line), 0));
}