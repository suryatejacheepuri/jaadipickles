import { joinSiteUrl } from './site-url';

export function productStructuredData(
  siteBase: string,
  input: {
  readonly name: string;
  readonly description: string;
  readonly slug: string;
  readonly imageUrl?: string | null;
  readonly sku: string;
  readonly price: number;
  readonly currency: string;
  readonly inStock: boolean;
  readonly categoryName: string;
}): Record<string, unknown> {
  const offers: Record<string, unknown> = {
    '@type': 'Offer',
    priceCurrency: input.currency,
    price: input.price.toFixed(2),
    availability: input.inStock ? 'https://schema.org/InStock' : 'https://schema.org/OutOfStock',
    url: joinSiteUrl(siteBase, `/products/${input.slug}`),
  };

  return {
    '@context': 'https://schema.org',
    '@type': 'Product',
    name: input.name,
    description: input.description,
    sku: input.sku,
    category: input.categoryName,
    image: input.imageUrl ? [input.imageUrl] : undefined,
    offers,
  };
}