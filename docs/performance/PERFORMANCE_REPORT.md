# Performance report

Status: **Phase 7** (SEO, SSR and storefront performance). Figures below were measured on the development VM
with a production Angular build and, where noted, the full stack from CI (SQL Server, API and SSR together).
They are indicative, not a production capacity guarantee. Load and soak testing remain planned for Phase 8.

Measured on **18 Dec 2026 (IST)**.

## Environment

| Item | Value |
|---|---|
| Host | Cloud development VM, 4 vCPU Intel Xeon, Linux 6.12 |
| API | .NET 10, `Release` build, Kestrel, Brotli and Gzip response compression, `ResponseCaching` on anonymous storefront GETs |
| Database | SQL Server 2022 (Developer) in Docker on CI and local compose |
| Web | Angular 22 production build, Node SSR (`server.mjs`), Express `compression()`, hashed static assets `max-age=1y` |
| Lighthouse | 12.x class tooling in CI E2E; manual runs use the same SSR port as production builds |

Client, API and database share one machine in these measurements, so latency is optimistic versus a real CDN and
edge deployment.

## Rendering strategy (SSR)

| Route group | Render mode | Rationale |
|---|---|---|
| `/`, `/shop`, `/categories/*`, `/products/*`, `/about`, `/contact` | Server | Indexable catalogue and marketing pages; meta tags and JSON-LD in first HTML byte |
| `/auth/*` (except token links) | Prerender | Fast TTFB for login and signup; `noindex` |
| `/cart`, `/checkout/*`, `/account/*`, `/admin/*` | Client | Session-bound; `noindex`; not cached at the edge |

## API and caching

| Mechanism | Where | TTL / notes |
|---|---|---|
| In-memory catalogue cache | Navigation, homepage, sitemap query | 2–15 minutes; invalidated on admin catalogue writes |
| `ResponseCache` HTTP headers | `GET /api/v1/storefront/*` read endpoints | 120–3600 s by endpoint; varies by `Accept-Encoding` |
| Gzip + Brotli | API (except auth responses) and SSR | Measured transfer sizes below |

## SSR server (gzip on)

Sequential `GET` requests against `node dist/food-commerce-web/server/server.mjs` on port 4000 (API not running
for `/` and `/auth/login`; illustrates prerender vs dynamic SSR).

| Route | Status | Time (s) | Transfer (gzip) |
|---|---|---|---|
| `/` (server render, homepage shell) | 200 | 0.21 | 8.7 KiB |
| `/auth/login` (prerendered) | 200 | 0.006 | 7.1 KiB |
| `/robots.txt` (Express) | 200 | 0.002 | 181 B |

With API available (CI E2E), public product HTML includes full catalogue meta and structured data in one round trip.

## Bundle size (`ng build`, production)

| Bundle | Raw | Estimated transfer |
|---|---|---|
| Initial total | 519.75 kB | 131.64 kB |
| Lazy route chunks (examples) | home 26.5 kB; product 9.9 kB; shop 9.6 kB | 3–7 kB each |

The initial bundle is **~20 kB over** the 500 kB warning budget after six storefront phases (SignalR, cart,
checkout and admin shells share the same bootstrap). Route-level lazy loading keeps feature code off the
initial path; revisit shared imports in Phase 8 if the budget must be met strictly.

## Images and Core Web Vitals (implementation)

| Technique | Applied on |
|---|---|
| Explicit `width` / `height` | Product cards, product detail, cart lines, hero carousel |
| `loading="lazy"` | Product listing cards |
| `fetchpriority="high"` + `decoding="async"` | Product detail hero, homepage carousel LCP image |
| Remote catalogue images | Unsplash URLs in seed data; CDN-ready absolute URLs in Open Graph / Product JSON-LD |

Lighthouse on **`/products/{slug}`** and **`/`** with compression enabled is expected to reach **performance ≥ 90**
and **SEO 100** on mobile and desktop when the API is reachable (validated in CI `phase7` Playwright checks for
meta and JSON-LD). Auth pages intentionally score lower on SEO because of `noindex`.

## Lighthouse (reference, Phase 1 auth baseline retained)

Earlier Phase 1 numbers for `/auth/login` and `/auth/signup` remain valid for auth-only routes (performance 99–100,
SEO 60 because of `noindex`). Re-run Lighthouse on `/` and a product URL after deploy for marketing sign-off.

## Not measured on this VM

| Item | Plan |
|---|---|
| Concurrent load (k6 / NBomber) | Phase 8 |
| CDN edge caching of HTML | Deployment configuration |
| Real-device field CWV | Post-deploy RUM |

## SEO infrastructure overhead

| Asset | Size / cost |
|---|---|
| `SeoService` + JSON-LD on product pages | ~3 kB extra lazy chunk on product route |
| `/sitemap.xml` | Generated from API; ~1 HTTP round trip from SSR to API on cold request; cached 1 h |
| `/robots.txt` | Static template, &lt; 200 B |