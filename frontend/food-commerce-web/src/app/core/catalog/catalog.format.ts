import { ProductCard } from './catalog.models';

export function formatMoney(amount: number, currency = 'INR'): string {
  return new Intl.NumberFormat('en-IN', { style: 'currency', currency, maximumFractionDigits: 0 }).format(amount);
}

export function productPriceLabel(product: ProductCard): string {
  return formatMoney(product.price, product.currency);
}

export function productCompareLabel(product: ProductCard): string | null {
  if (product.compareAtPrice == null || product.compareAtPrice <= product.price) {
    return null;
  }
  return formatMoney(product.compareAtPrice, product.currency);
}

export function discountPercent(product: ProductCard): number | null {
  if (product.compareAtPrice == null || product.compareAtPrice <= product.price) {
    return null;
  }
  return Math.round(((product.compareAtPrice - product.price) / product.compareAtPrice) * 100);
}