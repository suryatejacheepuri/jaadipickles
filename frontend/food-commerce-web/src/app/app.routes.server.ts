import { RenderMode, ServerRoute } from '@angular/ssr';

/**
 * Rendering strategy per route. Private pages render on the client only: they depend on the
 * in-memory session that exists only in the browser, and must never be cached or indexed.
 */
export const serverRoutes: ServerRoute[] = [
  { path: 'account', renderMode: RenderMode.Client },
  { path: 'account/**', renderMode: RenderMode.Client },
  { path: 'cart', renderMode: RenderMode.Client },
  { path: 'checkout', renderMode: RenderMode.Client },
  { path: 'checkout/**', renderMode: RenderMode.Client },
  { path: 'admin', renderMode: RenderMode.Client },
  { path: 'admin/**', renderMode: RenderMode.Client },
  { path: 'staff', renderMode: RenderMode.Client },
  { path: 'staff/**', renderMode: RenderMode.Client },
  { path: 'auth/verify-email', renderMode: RenderMode.Client },
  { path: 'auth/reset-password', renderMode: RenderMode.Client },
  { path: 'auth/**', renderMode: RenderMode.Prerender },
  { path: 'design-system', renderMode: RenderMode.Prerender },
  { path: '', renderMode: RenderMode.Server },
  { path: 'shop', renderMode: RenderMode.Server },
  { path: 'categories/**', renderMode: RenderMode.Server },
  { path: 'products/**', renderMode: RenderMode.Server },
  { path: 'about', renderMode: RenderMode.Server },
  { path: 'contact', renderMode: RenderMode.Server },
  { path: '**', renderMode: RenderMode.Server, status: 404 },
];
