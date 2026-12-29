import { parseStorefrontLink } from './storefront-link';

describe('parseStorefrontLink', () => {
  it('maps legacy product list links to shop', () => {
    expect(parseStorefrontLink('/products?category=pickles')).toEqual({
      path: '/shop',
      query: { categorySlug: 'pickles' },
    });
  });

  it('keeps product detail paths', () => {
    expect(parseStorefrontLink('/products/avakaya-mango-pickle')).toEqual({
      path: '/products/avakaya-mango-pickle',
      query: {},
    });
  });

  it('keeps category pages', () => {
    expect(parseStorefrontLink('/categories/pickles')).toEqual({
      path: '/categories/pickles',
      query: {},
    });
  });

  it('defaults missing urls to shop', () => {
    expect(parseStorefrontLink(null)).toEqual({ path: '/shop', query: {} });
  });
});