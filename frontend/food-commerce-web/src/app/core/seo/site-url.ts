import { inject, InjectionToken } from '@angular/core';
import { DOCUMENT } from '@angular/common';

/**
 * Canonical public origin (scheme + host, no trailing slash). Used for canonical links, Open Graph URLs
 * and JSON-LD. Overridden on the server via `SITE_BASE_URL`.
 */
export const SITE_BASE_URL = new InjectionToken<string>('SITE_BASE_URL', {
  providedIn: 'root',
  factory: () => {
    if (typeof globalThis !== 'undefined' && 'location' in globalThis) {
      const loc = (globalThis as Window & typeof globalThis).location;
      if (loc?.origin) {
        return loc.origin.replace(/\/$/, '');
      }
    }
    return 'https://www.jaadipickles.com';
  },
});

export function siteBaseUrl(): string {
  return inject(SITE_BASE_URL).replace(/\/$/, '');
}

export function absoluteUrl(path: string): string {
  const base = siteBaseUrl();
  const normalized = path.startsWith('/') ? path : `/${path}`;
  return `${base}${normalized}`;
}