# Performance report

Status: **Phase 1 baseline.** These numbers cover authentication and the server-rendered auth pages only.
No load, concurrency or soak testing has been done yet. That is planned for Phases 7 and 8, after catalogue,
cart and checkout exist. Do not read these figures as production capacity.

Measured on 17 Dec 2026 (IST).

## Environment

| Item | Value |
|---|---|
| Host | Cloud development VM, 4 vCPU Intel Xeon, Linux 6.12 |
| API | .NET 10.0.405, `Release` build, Kestrel over HTTP on `localhost:5091`, `Production`-like config with rate limits raised for measurement |
| Database | SQL Server 2022 (Developer) in Docker on the same VM |
| Web | Angular 22 production build, Node SSR server (`node dist/.../server/server.mjs`) on `localhost:4000`, gzip compression on |
| Lighthouse | 12.8.2, headless Chromium from Playwright 1.66, default throttling (mobile: simulated slow 4G and 4x CPU slowdown) |

The client, API and database share one machine, so network latency is close to zero. Real deployments will add
network round trips and TLS.

## API latency

Method: one warm-up pass, then sequential requests from a single client. Timings are client-side wall clock.

| Endpoint | n | p50 (ms) | p95 (ms) | max (ms) |
|---|---|---|---|---|
| `POST /api/v1/auth/login` (valid credentials) | 50 | 150.6 | 233.5 | 267.5 |
| `POST /api/v1/auth/login` (unknown email) | 50 | 147.7 | 208.2 | 241.1 |
| `POST /api/v1/auth/register` | 12 | 165.5 | 225.0 | n/a |
| `POST /api/v1/auth/refresh` | 50 | 6.4 | 9.4 | 11.6 |
| `GET /api/v1/account/me` | 50 | 3.5 | 4.6 | 6.8 |

Notes:

- Login and register time is dominated by PBKDF2-SHA512 at 210,000 iterations. This cost is deliberate
  (see [SECURITY_REVIEW.md](../security/SECURITY_REVIEW.md)). Each login uses about 150 ms of one CPU core, so
  login throughput per instance is CPU bound. Size instances for that before any marketing launch.
- Unknown-email logins take about as long as real ones because the API hashes against a dummy hash. This
  shows the account-enumeration timing defence works.
- Register ran only 12 times because each run creates a real account and the register rate limit applies.

## SSR server

Method: 50 sequential `GET` requests per route against the production SSR server, before compression was added.
The HTML size is uncompressed.

| Route | Status | p50 (ms) | p95 (ms) | HTML (KB) |
|---|---|---|---|---|
| `/auth/login` (prerendered) | 200 | 1.7 | 4.2 | 27.2 |
| `/auth/signup` (prerendered) | 200 | 1.4 | 4.1 | 34.9 |
| `/` (prerendered) | 200 | 1.4 | 3.1 | 19.6 |
| Unknown route (server-rendered 404) | 404 | 12.6 | 30.6 | n/a |

With gzip enabled, the `/auth/login` response fell from 27.9 KB to 6.9 KB on the wire.

## Bundle size

From `ng build` (production):

| Bundle | Raw | Transfer (estimated) |
|---|---|---|
| Initial `main` | 348.52 kB | 94.93 kB |
| Initial `styles` | 9.76 kB | n/a |
| **Initial total** | **358.28 kB** | **97.32 kB** |
| Lazy route chunks | 0.7 to 13 kB each | n/a |

The budgets in `angular.json` warn at 500 kB and fail at 1 MB for the initial bundle.

## Lighthouse

Run against the SSR server with compression on. Scores are out of 100.

| Page | Device | Perf | A11y | Best practices | SEO | FCP | LCP | TBT | CLS | Page weight |
|---|---|---|---|---|---|---|---|---|---|---|
| `/auth/login` | Mobile | 100 | 100 | 100 | 60 | 1.5 s | 1.5 s | 60 ms | 0 | 204 KiB |
| `/auth/signup` | Mobile | 99 | 100 | 100 | 60 | 1.5 s | 1.5 s | 80 ms | 0 | 208 KiB |
| `/auth/login` | Desktop | 100 | 100 | 100 | 60 | 0.3 s | 0.4 s | 0 ms | 0.01 | 204 KiB |
| `/auth/signup` | Desktop | 100 | 100 | 100 | 60 | 0.3 s | 0.4 s | 0 ms | 0.002 | 208 KiB |

- Before compression, mobile performance was 90 for login and 91 for signup, with FCP 2.7 s and LCP 2.9 s.
  Adding `compression()` to the Express SSR server fixed this.
- SEO is 60 **on purpose**. Auth pages send `noindex`, so Lighthouse marks them as not indexable. Public catalogue
  pages in later phases must reach 100 on SEO.
- Lighthouse still reports about 40 KiB of unused JavaScript. This is the Angular framework code shared by the
  initial routes. Revisit it when the storefront adds more routes.

## Not measured yet

- Concurrent load and throughput (planned for Phase 7 or 8, with k6 or NBomber against a deployed environment).
- Database performance at realistic data volumes (catalogue, orders).
- Real-network and CDN behaviour, TLS cost, and cold starts on the hosting platform.
- Lighthouse on tablet and on authenticated pages.
