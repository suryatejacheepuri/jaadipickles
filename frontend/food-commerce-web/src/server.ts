import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse,
} from '@angular/ssr/node';
import compression from 'compression';
import express from 'express';
import { join } from 'node:path';

const browserDistFolder = join(import.meta.dirname, '../browser');
const localSsrApi = 'http://127.0.0.1:5080/api/v1';
const appServiceApi =
  'https://jaadipickles-cgftf7d5etdderfy.centralindia-01.azurewebsites.net/api/v1';
const apiBase = (
  process.env['SSR_API_BASE_URL'] ?? (process.env['NODE_ENV'] === 'production' ? appServiceApi : localSsrApi)
).replace(/\/$/, '');
const siteBase = (process.env['SITE_BASE_URL'] ?? 'http://localhost:4000').replace(/\/$/, '');

const app = express();
app.disable('x-powered-by');
app.use((_req, res, next) => {
  res.setHeader('X-Content-Type-Options', 'nosniff');
  res.setHeader('X-Frame-Options', 'DENY');
  res.setHeader('Referrer-Policy', 'strict-origin-when-cross-origin');
  res.setHeader(
    'Content-Security-Policy',
    "default-src 'self'; script-src 'self' 'unsafe-inline' https://checkout.razorpay.com; style-src 'self' 'unsafe-inline'; img-src 'self' https: data:; font-src 'self' data:; connect-src 'self' https://jaadipickles-cgftf7d5etdderfy.centralindia-01.azurewebsites.net wss: https://api.razorpay.com; frame-src https://api.razorpay.com https://checkout.razorpay.com; base-uri 'self'; form-action 'self'; frame-ancestors 'none'",
  );
  next();
});
app.use(compression());
const angularApp = new AngularNodeAppEngine();

type SitemapEntry = { path: string; lastModifiedUtc: string | null };

async function fetchSitemapEntries(): Promise<SitemapEntry[]> {
  const response = await fetch(`${apiBase}/storefront/sitemap`, {
    headers: { Accept: 'application/json' },
  });
  if (!response.ok) {
    throw new Error(`Sitemap API returned ${response.status}`);
  }
  const body = (await response.json()) as Array<{ path: string; lastModifiedUtc: string | null }>;
  return body.map((e) => ({ path: e.path, lastModifiedUtc: e.lastModifiedUtc }));
}

function escapeXml(value: string): string {
  return value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&apos;');
}

function buildSitemapXml(entries: SitemapEntry[]): string {
  const urls = entries
    .map((entry) => {
      const loc = `${siteBase}${entry.path.startsWith('/') ? entry.path : `/${entry.path}`}`;
      const lastmod = entry.lastModifiedUtc
        ? `<lastmod>${new Date(entry.lastModifiedUtc).toISOString()}</lastmod>`
        : '';
      return `<url><loc>${escapeXml(loc)}</loc>${lastmod}</url>`;
    })
    .join('');
  return `<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">${urls}</urlset>`;
}

app.get('/robots.txt', (_req, res) => {
  const body = [
    'User-agent: *',
    'Allow: /',
    'Disallow: /auth/',
    'Disallow: /account',
    'Disallow: /cart',
    'Disallow: /checkout',
    'Disallow: /admin',
    'Disallow: /design-system',
    '',
    `Sitemap: ${siteBase}/sitemap.xml`,
    '',
  ].join('\n');
  res.type('text/plain').set('Cache-Control', 'public, max-age=3600').send(body);
});

app.get('/sitemap.xml', async (_req, res) => {
  try {
    const entries = await fetchSitemapEntries();
    res
      .type('application/xml')
      .set('Cache-Control', 'public, max-age=3600')
      .send(buildSitemapXml(entries));
  } catch (error) {
    console.error('sitemap.xml', error);
    res.status(503).type('text/plain').send('Sitemap temporarily unavailable');
  }
});

/**
 * Serve static files from /browser
 */
app.use(
  express.static(browserDistFolder, {
    maxAge: '1y',
    index: false,
    redirect: false,
    immutable: true,
  }),
);

/**
 * Handle all other requests by rendering the Angular application.
 */
app.use((req, res, next) => {
  angularApp
    .handle(req)
    .then((response) => (response ? writeResponseToNodeResponse(response, res) : next()))
    .catch(next);
});

/**
 * Start the server if this module is the main entry point, or it is ran via PM2.
 * The server listens on the port defined by the `PORT` environment variable, or defaults to 4000.
 */
if (isMainModule(import.meta.url) || process.env['pm_id']) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }

    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

/**
 * Request handler used by the Angular CLI (for dev-server and during build) or Firebase Cloud Functions.
 */
export const reqHandler = createNodeRequestHandler(app);