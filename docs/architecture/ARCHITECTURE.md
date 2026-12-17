# Architecture

Jaadi Pickles is a food-commerce platform for homemade pickles, podis, snacks and other food
products. The catalogue is data-driven: categories, product attributes, banners and prices are all
managed by administrators, so new food types need no code changes.

This document describes the target architecture and what exists today. Phase status is tracked in
[`docs/IMPLEMENTATION_STATUS.md`](../IMPLEMENTATION_STATUS.md).

## System overview

```mermaid
flowchart LR
  subgraph Browser
    SPA[Angular app<br/>hydrated SPA]
  end
  subgraph Edge
    RP[Reverse proxy / CDN<br/>TLS, static assets]
  end
  subgraph Web tier
    SSR[Angular SSR<br/>Node/Express]
  end
  subgraph API tier
    API[ASP.NET Core API<br/>/api/v1]
    HUB[SignalR hubs<br/>Phase 4]
    W[Outbox dispatcher<br/>Phase 4]
  end
  DB[(SQL Server)]
  RZ[Razorpay<br/>Phase 5]
  MAIL[Email provider]

  SPA -- HTML/JS --> RP
  RP -- pages --> SSR
  RP -- /api --> API
  SPA -. websocket .-> HUB
  API --> DB
  W --> DB
  W --> HUB
  API --> RZ
  RZ -- webhooks --> API
  API --> MAIL
```

The browser talks to one origin. The reverse proxy routes `/api/*` to the API and everything else
to the SSR server. Keeping the API same-origin means the refresh-token cookie is first-party and
can be `SameSite=Strict`, and no CORS is needed in production.

## Repository layout

```
frontend/food-commerce-web/        Angular 22 standalone app with SSR
backend/FoodCommerce.sln
backend/FoodCommerce.Api/            HTTP surface: controllers, auth, middleware, rate limits
backend/FoodCommerce.Application/    Use cases, contracts, validation, abstractions
backend/FoodCommerce.Domain/         Entities, invariants, domain rules (no dependencies)
backend/FoodCommerce.Infrastructure/ EF Core, SQL Server, security services, email
tests/FoodCommerce.UnitTests/        xUnit: domain, validation, security services
tests/FoodCommerce.IntegrationTests/ xUnit + Testcontainers SQL Server + WebApplicationFactory
tests/FoodCommerce.E2ETests/         Playwright: desktop and mobile browser flows
docs/                                Architecture, database, API, security, testing, deployment
```

## Backend: Clean Architecture

Dependencies point inwards: `Api → Application → Domain`, and `Infrastructure → Application`.
The Domain project references nothing.

| Layer | Responsibility | Examples |
|---|---|---|
| Domain | Entities and invariants that must hold regardless of caller | `User.RecordFailedSignIn` lockout rules, `RefreshToken.Rotate`, `ProductVariant.EffectivePrice`, order price snapshots |
| Application | Use cases orchestrating domain + persistence; request validation; result types | `AuthService`, FluentValidation validators, `Result<T>`/`Error` |
| Infrastructure | Technical implementations of application abstractions | `ApplicationDbContext`, entity configurations, migrations, PBKDF2 hasher, JWT issuer, email sender |
| Api | HTTP translation only: binding, status codes, cookies, policies | `AuthController`, `RefreshTokenCookie`, rate limiting, security headers, ProblemDetails |

Controllers contain no business logic. They call one application service and translate the
`Result` to an HTTP response (`HttpExtensions.ToProblem`). Expected failures (validation, conflicts,
invalid credentials) are `Result` values, not exceptions. Unexpected exceptions are handled by
`GlobalExceptionHandler` and return a generic RFC 9457 problem with a trace id.

Application code depends on `IApplicationDbContext` (EF Core `DbSet`s) rather than a repository per
entity. EF Core already is a unit of work and repository, and an extra layer would hide the query
shape needed for projections and to avoid N+1 queries.

### Cross-cutting concerns

| Concern | Implementation |
|---|---|
| Versioning | `Asp.Versioning` URL segment (`/api/v1/...`), OpenAPI document per version at `/openapi/v1.json` (Development only) |
| Errors | `ProblemDetails` everywhere, with a stable machine-readable `code` extension and `errors` for field validation |
| Logging | Serilog: console in development, compact JSON in production; request logging with correlation id; passwords and tokens are never logged |
| Validation | FluentValidation in the Application layer. The Angular rules mirror it for fast feedback, but the server is authoritative |
| Concurrency | `rowversion` optimistic concurrency on users, refresh tokens, products, variants, inventory, carts, coupons, orders, payments |
| Time | `TimeProvider` injected everywhere so lockout, expiry and rotation are testable |
| Health | `/health/live` (process) and `/health/ready` (database) |
| Security headers | `SecurityHeadersMiddleware`: nosniff, frame denial, referrer policy, CSP for API responses, `Cache-Control: no-store` on auth responses |
| Compression | Brotli/Gzip for responses, except `/api/v1/auth/*` to avoid compression side-channel attacks on secrets |

## Authentication design

```mermaid
sequenceDiagram
  participant B as Browser (Angular)
  participant A as API
  participant D as SQL Server
  B->>A: POST /auth/login {email, password} + X-Requested-With
  A->>D: load user (by normalized email)
  A->>A: PBKDF2 verify, lockout check
  A->>D: insert RefreshToken(hash), audit log
  A-->>B: 200 {accessToken (15 min), user} + Set-Cookie __Secure-jp_refresh (HttpOnly, Secure, SameSite=Strict, Path=/api/v1/auth)
  Note over B: access token kept in memory only
  B->>A: GET /account/me (Authorization: Bearer)
  A-->>B: 200
  B->>A: POST /auth/refresh (cookie sent automatically)
  A->>D: revoke old token, insert successor (same family)
  A-->>B: 200 new access token + rotated cookie
```

- **Passwords** are hashed with PBKDF2-HMAC-SHA512 at 210,000 iterations (ASP.NET Core Identity v3
  format). Hashes are upgraded transparently when the work factor increases.
- **Access tokens** are short-lived (15 minutes) JWTs signed with HS256. They hold the user id,
  email, name, email-verified flag and roles. They live only in memory in the browser and are never
  written to `localStorage` or `sessionStorage`. They are not individually revocable, so an access
  token remains valid for up to 15 minutes after logout or a password reset. Refresh tokens are
  revoked immediately in both cases.
- **Refresh tokens** are 384-bit random values. Only their SHA-256 hash is stored. Each refresh
  rotates the token within a *family*. Presenting a token that was already rotated revokes the whole
  family, because it means the token was stolen. A short grace window (15 s) tolerates two tabs
  refreshing at the same moment. Families have an absolute lifetime of 30 days, so a session cannot
  be extended forever.
- **CSRF**: the refresh cookie is `SameSite=Strict` and scoped to `/api/v1/auth`. In addition, every
  auth endpoint requires the custom header `X-Requested-With: JaadiPickles`. A cross-site form cannot
  set that header, and a cross-site `fetch` with it triggers a CORS preflight that is refused.
- **Brute force**: 5 consecutive failures lock the account for 15 minutes (`423 Locked`), and per-IP
  rate limits apply to login, registration, refresh and recovery endpoints (`429` with
  `Retry-After`). Unknown emails run a dummy hash verification so response timing does not reveal
  whether an account exists.
- **Email verification and password recovery** use single-purpose, single-use tokens
  (`UserSecurityTokens`). The emailed token is random; only its hash is stored. A password reset
  rotates the security stamp and revokes all refresh tokens. Email delivery is behind `IEmailSender`.
  Today it logs messages in development; a provider is needed before production (see
  [Deployment guide](../deployment/DEPLOYMENT_GUIDE.md)).
- **Authorization** uses a fallback policy: every endpoint requires an authenticated user unless it
  opts out with `[AllowAnonymous]`. Roles are `Customer`, `Admin`, `CatalogManager` and
  `OrderManager`, with named policies for admin areas.

## Frontend architecture

- **Angular 22, standalone, zoneless, signals.** Every component is `OnPush`. State is held in
  signals, and RxJS is used for HTTP and event streams.
- **Routing**: every feature is lazy-loaded (`loadComponent`), so each route is its own chunk.
  Render modes are chosen per route in `app.routes.server.ts`:
  - Public pages are prerendered or server-rendered for SEO.
  - Private pages (`/account`, token-bearing links) render on the client only, and every auth page
    is `noindex`.
- **Session**: `AuthService` owns the session.
  - On first render it restores a returning visitor's session with one silent refresh. A
    non-secret `jp_has_session` hint cookie avoids this call for anonymous visitors.
  - Refresh is single-flight, so concurrent callers share one rotation.
  - A timer refreshes one minute before the access token expires.
- **HTTP**: `authInterceptor` attaches the CSRF header and bearer token only to API URLs. On a
  `401` it refreshes once and retries. If that fails, it signs the user out and redirects to sign-in
  with a safe return URL.
- **Guards** (`authGuard`, `guestGuard`, `roleGuard`) wait for session restoration. They are a UX
  convenience only, because the API enforces every authorization decision.
- **Structure**:
  - `core/`: singletons such as API config, auth and SEO.
  - `shared/ui/`: the design system components.
  - `shared/validation` and `shared/forms`: pure helpers.
  - `features/*`: pages.
  - `layout/`: the site shell.

  Components hold view state only. Rules live in services and pure functions.
- **Design system**: CSS custom properties (`--jp-*`) and Sass breakpoint mixins, with self-hosted
  variable fonts. See [Design system](../design/DESIGN_SYSTEM.md).

## Planned architecture for later phases

These parts are designed and reflected in the schema but **not implemented yet**:

| Capability | Design |
|---|---|
| Real-time prices and inventory (Phase 4) | A price or stock change is saved in the same transaction as an `OutboxMessage`. A background dispatcher publishes committed messages to SignalR groups (per product and per cart) and marks them processed, so nothing is broadcast before commit. Clients reconcile through the REST API after reconnecting. A Redis backplane or Azure SignalR Service is used when running more than one instance. |
| Server-authoritative cart pricing (Phase 4) | Cart lines store the price version seen. Every cart change and checkout re-reads variant prices and inventory. A mismatch returns a "price changed" response that the UI must show before payment. |
| Checkout and payments (Phase 5) | Order totals are computed on the server only. Razorpay orders are created server-side. Checkout callback signatures and webhook signatures are verified with HMAC-SHA256. Webhooks are deduplicated by unique `ProviderEventId`. Payment and order state machines are enforced in the domain, and `PaymentTransactions` keeps an append-only log. |
| Orders (Phase 6) | `OrderItems` snapshot product name, SKU, variant, unit price and tax, so later price changes never alter confirmed orders. Status transitions are recorded in `OrderStatusHistory`. |
| SEO (Phase 7) | Slug URLs (`/products/{slug}`, `/categories/{slug}`), canonical/Open Graph/structured data via `SeoService`, sitemap and robots generated from the catalogue. |
