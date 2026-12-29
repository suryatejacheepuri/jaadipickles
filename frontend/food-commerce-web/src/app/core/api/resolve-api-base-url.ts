/**
 * Production Static Web Apps do not proxy /api until the Web App is linked under SWA → APIs.
 * Until then, call the App Service API directly from the browser (requires CORS on the API).
 */
export const AZURE_APP_SERVICE_API_BASE =
  'https://jaadipickles-cgftf7d5etdderfy.centralindia-01.azurewebsites.net/api/v1';

export function resolveBrowserApiBaseUrl(): string {
  if (typeof globalThis.location === 'undefined') {
    return '/api/v1';
  }

  if (globalThis.location.hostname.endsWith('.azurestaticapps.net')) {
    return AZURE_APP_SERVICE_API_BASE;
  }

  return '/api/v1';
}

export function resolveCommerceHubUrl(apiBase: string): string {
  if (apiBase.startsWith('http://') || apiBase.startsWith('https://')) {
    const origin = apiBase.replace(/\/api\/v1\/?$/i, '');
    return `${origin}/hubs/commerce`;
  }

  return '/hubs/commerce';
}