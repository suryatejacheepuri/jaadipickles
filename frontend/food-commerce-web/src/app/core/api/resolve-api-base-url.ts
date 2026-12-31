/**
 * Production Static Web Apps do not proxy /api until the Web App is linked under SWA → APIs.
 * Until then, call the App Service API directly from the browser (requires CORS on the API).
 */
export const AZURE_APP_SERVICE_API_BASE =
  'https://jaadipickles-cgftf7d5etdderfy.centralindia-01.azurewebsites.net/api/v1';

function isLocalDevHost(hostname: string): boolean {
  return hostname === 'localhost' || hostname === '127.0.0.1';
}

/**
 * SWA often does not proxy `/api` (404 on catalog-media images). Use the App Service API
 * for every deployed host; only local dev uses the Angular/vite `/api/v1` proxy.
 */
export function resolveBrowserApiBaseUrl(): string {
  if (typeof globalThis.location === 'undefined') {
    return AZURE_APP_SERVICE_API_BASE;
  }

  if (isLocalDevHost(globalThis.location.hostname)) {
    return '/api/v1';
  }

  return AZURE_APP_SERVICE_API_BASE;
}

export function resolveCommerceHubUrl(apiBase: string): string {
  if (apiBase.startsWith('http://') || apiBase.startsWith('https://')) {
    const origin = apiBase.replace(/\/api\/v1\/?$/i, '');
    return `${origin}/hubs/commerce`;
  }

  return '/hubs/commerce';
}