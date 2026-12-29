# Implementation status

Last updated: 18 Dec 2026 (IST), end of **Phase 8** (security hardening and automated testing).

**Nothing has been deployed, and the platform is not production-ready.**
Phases 1–7 are implemented in code; evidence is in the test suites below and screenshots in the Project store
`media/phase7/` (and earlier phase folders).

## Status categories

| Category | Meaning |
|---|---|
| **Implemented and tested** | Code exists and automated tests exercise it. The evidence column names the tests. |
| **Implemented, not yet tested** | Code exists but no automated test covers this behaviour, or it was only checked by hand. |
| **Requires external credentials** | The code path exists, but real behaviour needs third-party credentials that are not configured. |
| **Requires deployment configuration** | Works locally, but needs infrastructure or settings that only exist in a deployed environment. |
| **Designed, not implemented** | Covered in the architecture and database design docs only. No feature code yet. |

Test suite names below refer to [TEST_RESULTS.md](testing/TEST_RESULTS.md): **U** is backend unit, **I** is
backend integration (real SQL Server), **F** is frontend unit and **E** is Playwright end-to-end (desktop and mobile).

## Phase 1 scope

### Foundations

| Item | Status | Evidence / notes |
|---|---|---|
| Monorepo layout (spec §20): `frontend/`, `backend/` (Api, Application, Domain, Infrastructure), `tests/`, `docs/` | Implemented | Repository structure. |
| .NET 10 Clean Architecture solution, warnings as errors | Implemented and tested | `dotnet build` gives 0 warnings. Layer references follow the dependency rule (see [ARCHITECTURE.md](architecture/ARCHITECTURE.md)). |
| Angular 22 standalone, zoneless, SSR app with per-route render modes | Implemented and tested | F, E. `ng build` prerenders 5 routes. The unknown route is server-rendered with HTTP 404. |
| Problem Details errors with stable `code`, API versioning (`/api/v1`) | Implemented and tested | I (`Register_validates_every_field_server_side`, `Unknown_api_version_is_never_served`). |
| Security headers and HSTS | Implemented and tested | I (`Security_headers_are_present_on_api_responses`). HSTS is sent only outside Development. |
| Health endpoints (`/health/live`, `/health/ready` with database check) | Implemented and tested | I (`Health_endpoints_report_database_readiness`). |
| Structured logging (Serilog), `X-Correlation-ID` propagation | Implemented, not yet tested | Checked by hand in local logs only. |
| Gzip compression on the SSR server | Implemented, not yet tested | Measured with Lighthouse ([PERFORMANCE_REPORT.md](performance/PERFORMANCE_REPORT.md)). No automated assertion. |
| CI pipeline (backend build and tests, migration drift check, frontend tests and build, E2E) | Implemented | `.github/workflows/ci.yml`. The PR checks show the latest result. |
| Local SQL Server via `docker-compose.yml` | Implemented and tested | Used for E2E and migration verification. |

### Database

| Item | Status | Evidence / notes |
|---|---|---|
| Full schema design for every spec §14 entity | Implemented | [DATABASE_DESIGN.md](database/DATABASE_DESIGN.md). |
| EF Core model and initial migration for all entities (31 tables, 102 indexes, 38 foreign keys, 24 check constraints) | Implemented and tested | Applied to SQL Server 2022 in Docker and verified by querying the catalogue. I applies migrations on every run. CI runs `has-pending-model-changes`. |
| Feature code using cart / order / payment tables | Implemented and tested | Phase 4 cart; Phase 5 checkout (`CheckoutPaymentTests`, E `phase5.spec.ts`). |

### Design system

| Item | Status | Evidence / notes |
|---|---|---|
| Tokens (colour, type, spacing, radius, shadow, motion, breakpoints), self-hosted fonts | Implemented | `src/styles/`. Contrast ratios documented in [DESIGN_SYSTEM.md](design/DESIGN_SYSTEM.md). |
| Components: button, input/field, password field, alert, toast, dialog, icon, spinner, skeleton, empty state, error state | Implemented and tested | F covers the auth pages that use them. E covers them in the browser. Showcase at `/design-system`. |
| Written visual acceptance criteria (23) | Implemented | DESIGN_SYSTEM.md. Reviewed against desktop and mobile screenshots. |
| Accessibility of auth pages | Implemented and tested | Lighthouse accessibility 100 on login and signup (mobile and desktop). Focus moves to the first invalid field (F, E). |
| Tablet layout | Implemented, not yet tested | Reviewed by hand only. No tablet Playwright project yet. |

### Authentication (spec §4)

| Item | Status | Evidence / notes |
|---|---|---|
| Signup: full name, email, mobile (+91), password, confirm; client and server validation; strong password policy | Implemented and tested | U (`AuthValidationTests`), I (`Register_validates_every_field_server_side`), F, E. |
| Duplicate email and mobile prevention (case- and format-insensitive, race-safe) | Implemented and tested | I (`Register_rejects_duplicate_*`, `Concurrent_registrations_with_same_email_create_exactly_one_account`), E. |
| Password hashing (PBKDF2-SHA512, 210k iterations, per-user salt, rehash on upgrade) | Implemented and tested | U (`SecurityServicesTests`), I. |
| Loading, success and error states on signup and login | Implemented and tested | F, E, screenshots. |
| Login with generic failures and timing equalisation | Implemented and tested | I (`Login_failures_are_generic_*`), E. Timing measured in PERFORMANCE_REPORT.md. |
| Access token (15-minute JWT, kept in memory only) | Implemented and tested | U, I, F. |
| Refresh token rotation in an HttpOnly, Secure, SameSite=Strict cookie; reuse detection revokes the family | Implemented and tested | U (`RefreshTokenTests`), I (`SessionTests`). |
| Logout (this device) | Implemented and tested | I (`Logout_*`), E. |
| Session expiry handling (silent refresh, single-flight, sign out on failure) and session restore after reload | Implemented and tested | F (`AuthService`, `authInterceptor`), E (reload test). |
| Protected routes, guest-only routes, safe return URLs | Implemented and tested | F (`safeReturnUrl`), E. |
| Role-based authorization (Customer, Admin) | Implemented and tested | I (`Admin_endpoint_enforces_role_based_access`). There is no admin UI yet (Phase 3). |
| Rate limiting (login, register, refresh, sensitive endpoints, global) | Implemented and tested | I (`Login_endpoint_is_rate_limited_per_client`). Limits are per instance (security finding F4). |
| Brute-force lockout (5 failures, 15 minutes, HTTP 423) | Implemented and tested | U, I (`Account_is_locked_*`). Lockout can be used for denial of service (finding F3, open). |
| CSRF protection (required custom header on auth endpoints, SameSite=Strict cookie) | Implemented and tested | I (`Auth_endpoints_require_anti_forgery_header`), F. |
| Email verification (single-use, expiring, hashed token; resend when signed in) | Implemented and tested | U, I (`Email_verification_link_confirms_email_once`, `Resend_verification_requires_authentication`). |
| Verify-email page in the web app | Implemented, not yet tested | Built and checked by hand. No E2E test, because it needs the emailed link. |
| Password recovery (no account enumeration, single-use token, revokes all sessions) | Implemented and tested | I (`Forgot_password_*`, `Password_reset_*`), E (forgot-password). |
| Reset-password page in the web app | Implemented, not yet tested | Built and checked by hand. No E2E test, because it needs the emailed link. |
| Sending real verification and reset emails | **Requires external credentials** | Only `LoggingEmailSender` exists. It logs links in Development and logs a warning without the link elsewhere. A provider (for example SES, SendGrid or Azure Communication Services) and credentials are needed. |
| Audit log of auth events | Implemented, partly tested | I asserts the registration and lockout audit rows. Other events, such as `auth.sign_in_succeeded` and `auth.refresh_token_reuse_detected`, are written but not asserted. |

### Deployment and operations

| Item | Status | Evidence / notes |
|---|---|---|
| Hosting, TLS, reverse proxy, domain | **Requires deployment configuration** | Not deployed. Target topology in [DEPLOYMENT_GUIDE.md](deployment/DEPLOYMENT_GUIDE.md). |
| Production secrets: JWT signing key, SQL connection string, email provider | **Requires deployment configuration** | Read from configuration or environment. None are in source except the documented dev-only SQL password. |
| Forwarded headers / trusted proxy setup for real client IPs (rate limits, audit) | **Requires deployment configuration** | Documented in DEPLOYMENT_GUIDE.md. |
| Persisted ASP.NET Data Protection keys | **Requires deployment configuration** | Not used today (accepted risk 5). Required before any feature uses Data Protection. |
| Distributed rate limiting for more than one instance | **Requires deployment configuration** | Finding F4. |
| Load, concurrency and soak testing | Not yet tested | Planned for Phases 7 and 8. |

## Known issues (open)

| ID | Issue | Severity | Plan |
|---|---|---|---|
| F2 | Typing into a server-rendered auth form before hydration finishes can be lost, so submit says "required". | Low (usability) | Investigate with Angular event replay for input events, or disable inputs until hydrated. Tests currently wait for `networkidle`. |
| F3 | Account lockout abuse | Medium | **Mitigated** in Phase 8 (progressive lockout, delays, per-email limit, rolling lockout budget). |
| F4 | Per-instance rate limits | Medium | **Mitigated** for auth policies via SQL store; gateway limits still required for scale-out. |
| n/a | Access tokens stay valid for up to 15 minutes after logout or a password reset. | Accepted risk | Short lifetime limits the exposure. |
| n/a | No tablet E2E project. | Resolved in Phase 2 | Playwright `tablet` project (768×1024). |

See [SECURITY_REVIEW.md](security/SECURITY_REVIEW.md) for the full findings.

## Phase 2 scope

### Storefront API (`/api/v1/storefront/*`)

| Item | Status | Evidence / notes |
|---|---|---|
| DB-driven navigation (categories, children, cache 5 min) | Implemented and tested | I (`StorefrontTests.Navigation_returns_*`), F (`CatalogService`) |
| Homepage aggregation (banners, sections, brand story, testimonials) | Implemented and tested | I, F, E (`storefront.spec.ts`) |
| Product listing: search, category, price filters, sort, cursor pagination, in-stock filter | Implemented and tested | I (search, price, pagination, invalid cursor/range, in-stock), U (`ProductListCursorTests`) |
| Category discovery metadata by slug | Implemented and tested | I, E |
| Newsletter subscribe (validates email, logs request; no list storage yet) | Implemented and tested | I, F |
| Demo catalogue seed (Unsplash image URLs, pickles/snacks/podis) on `Database:SeedCatalogOnStartup` | Implemented and tested | I, local Development config, CI E2E (Development environment) |
| Empty catalogue / no search hits | Implemented and tested | I, E (stubbed + live) |

### Storefront web

| Item | Status | Evidence / notes |
|---|---|---|
| Site shell: primary nav, DB categories, search, mobile drawer, account entry | Implemented and tested | E (mobile nav open/close, navigation) |
| Homepage sections + footer newsletter | Implemented and tested | E, screenshots in Project store `media/phase2/` |
| Shop listing with filters, empty and error states | Implemented and tested | E (no hits, invalid prices, out-of-stock filter, pagination, API 500) |
| Category discovery pages | Implemented and tested | E |
| About and Contact pages (real copy; contact form client acknowledgement until ticketing API) | Implemented, not yet tested | E2E does not assert contact submit; manual check |
| Tablet layout | Implemented and tested | Playwright tablet project + screenshots |

## Phase 3 scope

### Storefront product detail

| Item | Status | Evidence / notes |
|---|---|---|
| `GET /storefront/products/{slug}` with gallery, variants, effective price, stock, food attributes | Implemented and tested | I (`Product_detail_*`, `AdminCatalogTests`), E (`phase3.spec.ts`) |
| Product page `/products/:slug` with variant picker and attribute list | Implemented and tested | E, screenshots |
| Seeded demo attributes (ingredients, spice, shelf life, storage, veg/non-veg, allergens) | Implemented and tested | I, E |
| Avakaya demo product with 250 g / 500 g / 1 kg variants | Implemented and tested | I, E |
| Product cards link to product detail URLs | Implemented and tested | E |

### Administration API (`/api/v1/admin/catalog/*`, role `Admin` or `CatalogManager`)

| Item | Status | Evidence / notes |
|---|---|---|
| Dashboard metrics (orders, revenue, customers, products, low stock, recent orders) | Implemented and tested | I, E |
| Categories list/create/update/deactivate (blocked when products remain) | Implemented and tested | I (`Category_create_*`); admin web list/create form (E) |
| Products list/detail, create draft, publish/unpublish, archive | Implemented and tested | I (`Product_publish_*`, `Product_archive_*`); E (product detail + create form) |
| Variant price update with SQL persistence, `PriceHistory`, `AuditLogs`, transactional `OutboxMessages` | Implemented and tested | I (`Price_change_persists_*`) |
| Price validation (discount ≤ selling ≤ base, non-negative) | Implemented and tested | U (`VariantPriceRulesTests`), I |
| Variant inventory adjustment | Implemented and tested | I (`Inventory_adjust_*`); E (save on pricing page) |
| Banners list/create | Implemented and tested | E (list/create UI only; no dedicated I case) |
| Post-commit SignalR hub event (`/hubs/commerce`, `priceChanged`); cart listeners deferred to Phase 4 | Implemented and tested | Outbox dispatcher + hub boundary in API |

### Administration web (`/admin/*`)

| Item | Status | Evidence / notes |
|---|---|---|
| Premium admin shell (dashboard, categories, products, pricing, banners) | Implemented and tested | E, screenshots |
| Product detail: edit name/description, publish, unpublish, archive | Implemented and tested | E (`admin-product-detail` flow in `phase3.spec.ts`) |
| Pricing page: variant prices + inventory adjustment | Implemented and tested | E (`admin-inventory` save in `phase3.spec.ts`) |
| Bootstrap administrator in Development (`BootstrapAdmin` config) | Implemented | `appsettings.Development.json`; used by E2E |
| Catalog media upload (Azure Blob) + multi-image admin UI | Implemented | `POST /api/v1/admin/catalog/media/upload`; Azurite in `docker-compose.yml` for local dev |

## Phase 4 scope

### Cart API (`/api/v1/cart/*`)

| Item | Status | Evidence / notes |
|---|---|---|
| Persistent cart (guest cookie + authenticated user), add / remove / quantity / variant change | Implemented and tested | I (`CartTests.Add_update_and_remove_cart_item_uses_server_prices`) |
| Server-calculated subtotal, catalogue discount, GST, delivery, coupon, grand total | Implemented and tested | U (`CartPricingTests`), I |
| Inventory validation, unavailable products, optimistic concurrency (`RowVersion`) | Implemented and tested | I, cart error codes |
| Price drift detection (`LastSeen*` vs live variant), acknowledge-prices | Implemented and tested | I (`Price_change_surfaces_as_cart_issue_until_acknowledged`) |
| Guest cart merge after login | Implemented and tested | API `POST /cart/merge`; web calls after `AuthService.ensureInitialized` |

### Real-time (spec §13)

| Item | Status | Evidence / notes |
|---|---|---|
| Outbox after commit for price, inventory, availability, category visibility, banners | Implemented and tested | I (`Price_change_persists_*`, `Inventory_outbox_is_written_when_stock_is_adjusted`) |
| SignalR hub `/hubs/commerce` + client with reconnect and API reconciliation | Implemented, not yet tested | Angular `CommerceRealtimeService`; manual/E2E partial (`phase4.spec.ts`) |
| Live product card price/stock overrides without full page reload | Implemented, not yet tested | `CommerceRealtimeService` + `ProductCardComponent` |

### Storefront web

| Item | Status | Evidence / notes |
|---|---|---|
| Cart page `/cart` with summary breakdown and price-change alerts | Implemented and tested | E `phase4.spec.ts`, screenshots spec |
| Header bag badge, product detail add-to-cart | Implemented and tested | E |
| `@microsoft/signalr` client, proxy `/hubs` in dev | Implemented | `proxy.conf.json`, `package.json` |

## Phase 5 scope

### Checkout and addresses

| Item | Status | Evidence / notes |
|---|---|---|
| `GET /checkout/preview`, `POST /checkout/orders` (idempotent), retry payment, payment status | Implemented and tested | I (`CheckoutPaymentTests`) |
| Account addresses CRUD + default | Implemented | API ` /account/addresses` |
| Server-calculated totals from cart snapshot; inventory reserve on order; clear cart on place | Implemented and tested | I |
| Premium checkout UI `/checkout`, payment retry `/checkout/payment/:id`, verified status `/checkout/complete/:id` | Implemented and tested | E (`phase5.spec.ts`), screenshots `media/phase5/` |
| Cart → checkout CTA | Implemented | E |

### Razorpay

| Item | Status | Evidence / notes |
|---|---|---|
| Server order creation, `checkout.js` integration (test/live), checkout signature verification | Implemented | `PaymentService`, `HttpRazorpayClient`; **Requires external credentials** for real Test/Live |
| Webhooks with HMAC verification, duplicate event protection (`ProviderEventId`) | Implemented and tested | I (`Duplicate_webhook_is_ignored_idempotently`) |
| Simulated mode (default dev/CI without keys); never mark paid from frontend alone | Implemented and tested | I, E |
| Failed payment / retry attempt numbering | Implemented | `RetryPaymentAsync`, payment pending page |
| Admin refunds API (test/simulated refund id) | Implemented | `POST /payments/orders/{id}/refunds` |
| Live credential setup | Documented | [RAZORPAY_SETUP.md](deployment/RAZORPAY_SETUP.md) |

## Phase 6 scope

### Order confirmation (spec §11)

| Item | Status | Evidence / notes |
|---|---|---|
| Success page only after verified server payment (`payment-status`) | Implemented and tested | E (`phase6.spec.ts`), screenshots `media/phase6/` |
| Order number, lines, total, address, estimated delivery, tracking when set | Implemented and tested | I (`OrderManagementTests`), E |
| Continue shopping and my orders links | Implemented and tested | E |

### Customer order history (spec §12)

| Item | Status | Evidence / notes |
|---|---|---|
| `GET /account/orders`, detail, cancel (rules enforced) | Implemented and tested | I (`Customer_sees_only_own_orders`, `Customer_cannot_cancel_shipped_order`) |
| Payment, fulfilment, tracking, cancellation and refund visibility | Implemented and tested | I, E |
| Customers isolated to own orders | Implemented and tested | I |

### Admin order management (spec §7)

| Item | Status | Evidence / notes |
|---|---|---|
| `GET /admin/orders` search/filter, detail, fulfilment + tracking updates | Implemented and tested | I (`Admin_updates_tracking_*`), E |
| Cancel, refunds (`OrderManagement` policy) | Implemented and tested | API `AdminOrdersController`; refunds via existing Razorpay simulated path |
| Order lifecycle + `OrderStatusHistory` on paid, cancel and fulfilment | Implemented and tested | U (`OrderStateMachineTests`) |
| Admin UI `/admin/orders` | Implemented and tested | E, screenshots |

## Phase 7 scope

### SEO and discoverability (spec §15)

| Item | Status | Evidence / notes |
|---|---|---|
| Server-rendered public routes (`/`, shop, categories, products, about, contact) | Implemented and tested | `app.routes.server.ts`, E (`phase7.spec.ts`) |
| Slug URLs (`/products/{slug}`, `/categories/{slug}`) | Implemented | Phases 2–3; canonical URLs in Phase 7 |
| Dynamic title, description, canonical, Open Graph, Twitter | Implemented and tested | `SeoService`, F (`seo.service.spec.ts`), E |
| Product, Breadcrumb, Organization JSON-LD | Implemented and tested | `structured-data.ts`, E |
| `/sitemap.xml` from catalogue | Implemented and tested | API `GET /storefront/sitemap`, I, E |
| `/robots.txt` with disallow for auth, account, cart, checkout, admin | Implemented and tested | `server.ts`, E |
| `noindex` on account, cart, checkout, admin, auth, design-system | Implemented | Page constructors / layouts |
| Client-only render for cart, checkout, account, admin | Implemented | `app.routes.server.ts` |

### Performance (spec §16)

| Item | Status | Evidence / notes |
|---|---|---|
| API response compression (Brotli/Gzip) | Implemented | `Program.cs` (Phase 1; auth excluded) |
| HTTP `ResponseCache` on storefront reads | Implemented | `StorefrontController` |
| In-memory catalogue caching (navigation, homepage, sitemap) | Implemented and tested | `CatalogQueries`, I |
| SSR gzip, long-cache static assets | Implemented, not yet tested | `server.ts`, [PERFORMANCE_REPORT.md](performance/PERFORMANCE_REPORT.md) |
| Lazy-loaded images, LCP `fetchpriority` on heroes | Implemented | `product-card`, `product.page`, `hero-carousel` |
| Cursor pagination (no full-catalogue load) | Implemented | Phase 2 |
| Measured performance report (no placeholders) | Implemented | PERFORMANCE_REPORT.md |

## Phase 8 scope

| Item | Status | Evidence / notes |
|---|---|---|
| Progressive lockout, failure delays, lockout budget | Implemented and tested | `AuthService`, `User.LockoutStreak`, I `SecurityHardeningTests` |
| SQL distributed auth rate limits + per-email login limit | Implemented and tested | `RateLimitCounters`, `LoginEmailRateLimitMiddleware`, I |
| Admin http(s) URL validation | Implemented and tested | `SafeHttpUrlRules`, U, I |
| SSR CSP and security headers | Implemented and tested | `server.ts`, E `phase8.spec.ts` |
| Payment failed webhook + admin refund | Implemented and tested | I `CheckoutPaymentTests` |
| CI vulnerability scanning | Implemented | `.github/workflows/ci.yml` |
| .NET 10 SDK namespace/build fixes | Implemented | `CommerceCart` aliases, `Directory.Build.props` |
| Playwright mobile / tablet / desktop | Implemented | Existing projects + `phase8.spec.ts` |
| Binary secure uploads | Designed, not implemented | URL-only media |
| Independent penetration test | Designed, not implemented | Phase 9 |
| Production deployment with secrets | **Requires deployment configuration** | [DEPLOYMENT_GUIDE.md](deployment/DEPLOYMENT_GUIDE.md) |

## Later phases

| Phase | Scope | Status |
|---|---|---|
| 9 | Final independent quality review and remediation | Not started |
