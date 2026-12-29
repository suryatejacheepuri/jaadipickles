export interface StorefrontLink {
  readonly path: string;
  readonly query: Record<string, string>;
}

const DEFAULT: StorefrontLink = { path: '/shop', query: {} };

/** Maps legacy `/products?category=` banner links to `/shop?categorySlug=` routes. */
export function parseStorefrontLink(url: string | null | undefined): StorefrontLink {
  if (!url?.trim()) {
    return DEFAULT;
  }

  const trimmed = url.trim();
  if (!trimmed.startsWith('/')) {
    return DEFAULT;
  }

  const [rawPath, qs] = trimmed.split('?');
  let path = rawPath || '/shop';

  if (path === '/products') {
    path = '/shop';
  }

  const query: Record<string, string> = {};
  if (qs) {
    for (const part of qs.split('&')) {
      const [key, value] = part.split('=');
      if (!key) {
        continue;
      }
      const normalizedKey = decodeURIComponent(key) === 'category' ? 'categorySlug' : decodeURIComponent(key);
      query[normalizedKey] = decodeURIComponent(value ?? '');
    }
  }

  return { path, query };
}

export function isInternalStorefrontLink(url: string): boolean {
  return url.startsWith('/');
}