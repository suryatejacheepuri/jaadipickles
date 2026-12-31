import { isBlobCatalogSource, resolveCatalogImageUrl } from './resolve-catalog-image-url';

const API = 'https://api.example.com/api/v1';

describe('resolveCatalogImageUrl', () => {
  it('keeps static /images/catalog assets on the site', () => {
    expect(resolveCatalogImageUrl('/images/catalog/products/x.jpg', API)).toBe('/images/catalog/products/x.jpg');
    expect(isBlobCatalogSource('/images/catalog/products/x.jpg')).toBe(false);
  });

  it('rewrites Azure blob URLs to the storefront proxy', () => {
    const src =
      'https://jaadi.blob.core.windows.net/catalog-media/catalog/2025/12/abc-photo.jpg';
    expect(resolveCatalogImageUrl(src, API)).toBe(
      `${API}/storefront/catalog-media/catalog/2025/12/abc-photo.jpg`,
    );
    expect(isBlobCatalogSource(src)).toBe(true);
  });

  it('rewrites site-relative catalog-media proxy paths', () => {
    const src =
      '/api/v1/storefront/catalog-media/Content/catalog/2026/12/0c14255b55ef4a289562c09ec6c78def-1000328855.jpg';
    expect(isBlobCatalogSource(src)).toBe(true);
    expect(resolveCatalogImageUrl(src, API)).toBe(
      `${API}/storefront/catalog-media/Content/catalog/2026/12/0c14255b55ef4a289562c09ec6c78def-1000328855.jpg`,
    );
  });

  it('prefixes Content/ when the blob key omits the content root folder', () => {
    const src = 'catalog/2026/12/0c14255b55ef4a289562c09ec6c78def-1000328855.jpg';
    expect(resolveCatalogImageUrl(src, API)).toBe(
      `${API}/storefront/catalog-media/Content/catalog/2026/12/0c14255b55ef4a289562c09ec6c78def-1000328855.jpg`,
    );
  });

  it('rewrites Content/catalog blob keys', () => {
    const key = 'Content/catalog/2026/12/abc-badminton.jpg';
    expect(resolveCatalogImageUrl(key, API)).toBe(
      `${API}/storefront/catalog-media/Content/catalog/2026/12/abc-badminton.jpg`,
    );
    expect(isBlobCatalogSource(key)).toBe(true);
  });

  it('rewrites an API proxy URL onto the current API base', () => {
    const src =
      'https://old-api.example.com/api/v1/storefront/catalog-media/Content/catalog/2025/12/abc-photo.jpg';
    expect(resolveCatalogImageUrl(src, API)).toBe(
      `${API}/storefront/catalog-media/Content/catalog/2025/12/abc-photo.jpg`,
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