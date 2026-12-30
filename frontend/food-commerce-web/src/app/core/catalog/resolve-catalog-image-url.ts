const BLOB_CATALOG_PATH =
  /\.blob\.core\.windows\.net\/[^/]+\/((?:[^/]+\/)?catalog\/[^?#]+)/i;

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
    const blobName = decodeURIComponent(blobMatch[1]);
    return `${apiBaseUrl.replace(/\/$/, '')}/storefront/catalog-media/${blobName}`;
  }

  return trimmed;
}