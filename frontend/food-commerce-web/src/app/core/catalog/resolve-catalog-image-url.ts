const BLOB_CATALOG_PATH =
  /\.blob\.core\.windows\.net\/[^/]+\/((?:[^/]+\/)?catalog\/[^?#]+)/i;

/** Blob object key in storage (path segment contains `catalog/`). */
const CATALOG_OBJECT_KEY = /(^|\/)catalog\/[^?#]+/i;

const STOREFRONT_PROXY_BLOB = /\/storefront\/catalog-media\/([^?#]+)/i;

/** Uploaded catalog blobs use `catalog/…` or `{contentRoot}/catalog/…` (e.g. `Content/catalog/…`). */
const BLOB_OBJECT_KEY = /^(?:[A-Za-z0-9._-]+\/)?catalog\//i;

const STATIC_CATALOG_ASSET = /^\/images\/catalog\//i;

function toProxyUrl(apiBaseUrl: string, blobName: string): string {
  const base = apiBaseUrl.replace(/\/$/, '');
  const path = blobName
    .replace(/^\/+/, '')
    .split('/')
    .map((segment) => encodeURIComponent(segment))
    .join('/');
  return `${base}/storefront/catalog-media/${path}`;
}

function catalogKeyFromPathname(pathname: string): string | null {
  if (!CATALOG_OBJECT_KEY.test(pathname)) {
    return null;
  }

  const idx = pathname.toLowerCase().lastIndexOf('/catalog/');
  if (idx < 0) {
    const slashCatalog = pathname.toLowerCase().indexOf('/catalog/');
    if (slashCatalog >= 0) {
      return decodeURIComponent(pathname.slice(slashCatalog + 1));
    }
    return null;
  }

  return decodeURIComponent(pathname.slice(idx + 1));
}

function extractProxyBlobName(src: string): string | null {
  const proxyMatch = STOREFRONT_PROXY_BLOB.exec(src);
  if (!proxyMatch?.[1]) {
    return null;
  }
  return decodeURIComponent(proxyMatch[1]);
}

/** True when the value refers to Azure catalog blob storage (not static `/images/catalog` assets). */
export function isBlobCatalogSource(src: string | null | undefined): boolean {
  if (!src?.trim()) {
    return false;
  }

  const trimmed = src.trim();
  if (STATIC_CATALOG_ASSET.test(trimmed)) {
    return false;
  }

  if (STOREFRONT_PROXY_BLOB.test(trimmed)) {
    return true;
  }

  if (BLOB_CATALOG_PATH.test(trimmed)) {
    return true;
  }

  if (BLOB_OBJECT_KEY.test(trimmed)) {
    return true;
  }

  if (trimmed.startsWith('http://') || trimmed.startsWith('https://')) {
    try {
      return catalogKeyFromPathname(new URL(trimmed).pathname) !== null;
    } catch {
      return false;
    }
  }

  return false;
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

  if (STATIC_CATALOG_ASSET.test(trimmed)) {
    return trimmed;
  }

  const proxyBlob = extractProxyBlobName(trimmed);
  if (proxyBlob) {
    return toProxyUrl(apiBaseUrl, proxyBlob);
  }

  if (trimmed.startsWith('/') && !trimmed.startsWith('//')) {
    return '';
  }

  const blobMatch = BLOB_CATALOG_PATH.exec(trimmed);
  if (blobMatch?.[1]) {
    return toProxyUrl(apiBaseUrl, decodeURIComponent(blobMatch[1]));
  }

  if (BLOB_OBJECT_KEY.test(trimmed)) {
    const key =
      /^catalog\//i.test(trimmed) && !/^Content\/catalog\//i.test(trimmed)
        ? `Content/${trimmed}`
        : trimmed;
    return toProxyUrl(apiBaseUrl, key);
  }

  if (trimmed.startsWith('http://') || trimmed.startsWith('https://')) {
    try {
      const key = catalogKeyFromPathname(new URL(trimmed).pathname);
      if (key) {
        return toProxyUrl(apiBaseUrl, key);
      }
    } catch {
      return '';
    }
  }

  return '';
}