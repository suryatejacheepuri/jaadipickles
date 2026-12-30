const BLOB_CATALOG_PATH =
  /\.blob\.core\.windows\.net\/[^/]+\/((?:[^/]+\/)?catalog\/[^?#]+)/i;

const CATALOG_BLOB_SEGMENT = /((?:[^/]+\/)?catalog\/[^?#]+)$/i;

function toProxyUrl(apiBaseUrl: string, blobName: string): string {
  const base = apiBaseUrl.replace(/\/$/, '');
  const path = blobName.replace(/^\/+/, '');
  return `${base}/storefront/catalog-media/${path}`;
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

  const blobMatch = BLOB_CATALOG_PATH.exec(trimmed);
  if (blobMatch?.[1]) {
    return toProxyUrl(apiBaseUrl, decodeURIComponent(blobMatch[1]));
  }

  if (trimmed.startsWith('http://') || trimmed.startsWith('https://')) {
    try {
      const pathname = new URL(trimmed).pathname;
      const segment = CATALOG_BLOB_SEGMENT.exec(pathname);
      if (segment?.[1]) {
        return toProxyUrl(apiBaseUrl, decodeURIComponent(segment[1].replace(/^\/+/, '')));
      }
    } catch {
      return trimmed;
    }
  }

  return trimmed;
}