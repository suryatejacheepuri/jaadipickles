import { resolveCatalogImageUrl } from './resolve-catalog-image-url';

const API = 'https://api.example.com/api/v1';

describe('resolveCatalogImageUrl', () => {
  it('keeps site-relative catalog paths', () => {
    expect(resolveCatalogImageUrl('/images/catalog/products/x.jpg', API)).toBe('/images/catalog/products/x.jpg');
  });

  it('rewrites Azure blob URLs to the storefront proxy', () => {
    const src =
      'https://jaadi.blob.core.windows.net/catalog-media/catalog/2025/12/abc-photo.jpg';
    expect(resolveCatalogImageUrl(src, API)).toBe(
      `${API}/storefront/catalog-media/catalog/2025/12/abc-photo.jpg`,
    );
  });

  it('rewrites an API proxy URL onto the current API base', () => {
    const src =
      'https://old-api.example.com/api/v1/storefront/catalog-media/catalog/2025/12/abc-photo.jpg';
    expect(resolveCatalogImageUrl(src, API)).toBe(
      `${API}/storefront/catalog-media/catalog/2025/12/abc-photo.jpg`,
    );
  });

  it('does not treat catalog-media container segment as the blob key', () => {
    const src =
      'https://api.example.com/api/v1/storefront/catalog-media/catalog/2025/12/file.webp';
    expect(resolveCatalogImageUrl(src, API)).toBe(
      `${API}/storefront/catalog-media/catalog/2025/12/file.webp`,
    );
  });
});