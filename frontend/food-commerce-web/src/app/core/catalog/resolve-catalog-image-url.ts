const BLOB_CATALOG_PATH =
  /\.blob\.core\.windows\.net\/[^/]+\/((?:[^/]+\/)?catalog\/[^?#]+)/i;

/** Blob object key in storage (must start with `catalog/`). */
const CATALOG_OBJECT_KEY = /(^|\/)catalog\/[^?#]+$/i;

const STOREFRONT_PROXY_BLOB = /\/storefront\/catalog-media\/([^?#]+)/i;

function toProxyUrl(apiBaseUrl: string, blobName: string): string {
  const base = apiBaseUrl.replace(/\/$/, '');
  const path = blobName.replace(/^\/+/, '');
  return `${base}/storefront/catalog-media/${path}`;
}

function catalogKeyFromPathname(pathname: string): string | null {
  const match = CATALOG_OBJECT_KEY.exec(pathname);
  if (!match) {
    return null;
  }

  const idx = pathname.lastIndexOf('/catalog/');
  if (idx < 0) {
    return null;
  }

  return decodeURIComponent(pathname.slice(idx + 1));
}

/** Serves private blob catalog images through the API when direct blob URLs are not public. */
export function resolveCatalogImageUrl(src: string | null | undefined, apiBaseUrl: string): string {
  if (!src) {
    return '';
  }

  const trimmed = src.trim();
  if (!trimmed) {
    return '';
  }

  if (trimmed.startsWith('/') && !trimmed.startsWith('//')) {
    return trimmed;
  }

  const proxyMatch = STOREFRONT_PROXY_BLOB.exec(trimmed);
  if (proxyMatch?.[1]) {
    return toProxyUrl(apiBaseUrl, decodeURIComponent(proxyMatch[1]));
  }

  const blobMatch = BLOB_CATALOG_PATH.exec(trimmed);
  if (blobMatch?.[1]) {
    return toProxyUrl(apiBaseUrl, decodeURIComponent(blobMatch[1]));
  }

  if (trimmed.startsWith('http://') || trimmed.startsWith('https://')) {
    try {
      const key = catalogKeyFromPathname(new URL(trimmed).pathname);
      if (key) {
        return toProxyUrl(apiBaseUrl, key);
      }
    } catch {
      return trimmed;
    }
  }

  return trimmed;
}