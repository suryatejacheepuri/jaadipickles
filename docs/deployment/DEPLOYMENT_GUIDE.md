# Deployment guide

> **Status:** Nothing is deployed to production yet. Phase 8 added SQL-backed auth rate limits,
> Production defaults in `appsettings.Production.json`, and CI dependency scanning. End-to-end hosted
> evidence still belongs in [Implementation status](../IMPLEMENTATION_STATUS.md) after a real deploy.

## Topology

```
Browser ──HTTPS──► Reverse proxy / CDN (TLS, HSTS, static caching)
                     ├── /api/*      ──► ASP.NET Core API (FoodCommerce.Api, Kestrel :8080)
                     ├── /health/*   ──► (internal only)
                     └── everything else ──► Angular SSR server (Node 22, :4000)
API ──► SQL Server (Azure SQL / SQL Server 2022)
```

The API and the web app **must share one public origin**, for example `https://www.jaadipickles.com`
with `/api` routed to the API. The refresh-token cookie is `SameSite=Strict` and scoped to
`/api/v1/auth`, and the SPA calls the relative URL `/api/v1`. A separate API domain would require
CORS and cross-site cookies, which the security design avoids.

## Build artefacts

| Component | Build | Output |
|---|---|---|
| API | `dotnet publish backend/FoodCommerce.Api -c Release -o out/api` | Framework-dependent .NET 10 app (`FoodCommerce.Api.dll`) |
| Web | `cd frontend/food-commerce-web && npm ci && npx ng build` | `dist/food-commerce-web/browser` (static, hashed assets) and `dist/food-commerce-web/server/server.mjs` (SSR) |
| Database | `dotnet tool run dotnet-ef migrations script --idempotent -p backend/FoodCommerce.Infrastructure -s backend/FoodCommerce.Infrastructure -o migrate.sql` | Reviewable, idempotent SQL script |

Run the web server with `PORT=4000 node dist/food-commerce-web/server/server.mjs`. It serves
prerendered pages, server-renders the rest, and serves static files with a one-year cache (file
names are content-hashed).

## API configuration

All settings can be supplied as environment variables, using `__` for nesting (for example
`Jwt__SigningKey`). **Secrets must come from a secret store** (Azure Key Vault, AWS Secrets Manager,
Kubernetes secrets) and never from source or images.

| Setting | Required | Secret | Notes |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | yes | no | `Production` |
| `ConnectionStrings__FoodCommerce` | yes | **yes** | Use a least-privilege SQL login (data reader/writer + execute), not `sa`. Set `Encrypt=true`. |
| `Jwt__SigningKey` | yes | **yes** | Base64 string of at least 32 random bytes, e.g. `openssl rand -base64 48`. The API refuses to start without it. Rotating it signs everyone out (refresh still works, so users only see a silent refresh). |
| `Jwt__Issuer`, `Jwt__Audience` | no | no | Defaults: `https://api.jaadipickles.com`, `jaadi-pickles-web` |
| `Auth__PublicAppUrl` | yes | no | Public web origin used in email links, e.g. `https://www.jaadipickles.com` |
| `Auth__RefreshCookie__Domain` | no | no | Leave unset (host-only cookie), which is the most restrictive option |
| `Cors__AllowedOrigins__0` | no | no | Not needed when same-origin; only list trusted origins |
| `ReverseProxy__KnownProxies__0` | yes behind a proxy | no | IP of the proxy, so client IPs (rate limiting, audit) come from `X-Forwarded-For` safely |
| `Database__ApplyMigrationsOnStartup` | no | no | **`true`** in `appsettings.Production.json` for Azure: pending EF migrations apply when the API starts after each deploy. Override with App Service setting `false` only if you return to manual SQL scripts. The SQL login must allow DDL (see Database). |
| `BootstrapAdmin__Email`, `BootstrapAdmin__Password` | first deploy only | **yes** | Creates the first administrator if that email doesn't exist. Remove after first start and change the password. |
| `PasswordHashing__Iterations` | no | no | Default 210,000. Raise over time; existing hashes upgrade on sign-in. |
| `RateLimiting__UseSqlServerStore` | no | no | `true` in `appsettings.Production.json` so auth limits are shared across API instances |
| `RateLimiting__LoginPerEmail__*` | no | no | Per-email sign-in throttle (default 20 / 15 min) |
| `RateLimiting__*` | no | no | Other defaults in `appsettings.json` |
| `Email__Provider` and provider settings | **yes before launch** | **yes** | **Not implemented yet.** Without a provider, verification and reset emails are not sent (a warning is logged without the link). |
| `Media__AzureBlobConnectionString` | yes (prod) | **yes** | Storage account for catalog images (products, categories, banners). |
| `Media__ContainerName` | no | no | Default `catalog-media`. Create the container or allow the API to create it on first upload. |
| `Media__PublicBaseUrl` | recommended | no | CDN or blob public base URL returned to the storefront (e.g. `https://cdn.jaadipickles.com/catalog-media`). |
| `FileStorage__AzureConnectionString` | alt. to Media | **yes** | Same as `Media__AzureBlobConnectionString` when using existing App Service settings. |
| `FileStorage__AzureContainer` | alt. | no | Maps to container name (e.g. `content`). |
| `FileStorage__ContentRootPath` | no | no | Blob folder prefix inside the container (e.g. `Content` → blobs under `Content/catalog/...`). |
| `FileStorage__MaxFileSizeBytes` | no | no | Max upload size (e.g. `10485760` for 10 MB). |
| `FileStorage__PublicBaseUrl` | recommended | no | Same as `Media__PublicBaseUrl` when using `FileStorage__*` only. |

**Upload 500 / `server.error`:** usually missing `Media__PublicBaseUrl` / `FileStorage__PublicBaseUrl`, an invalid storage connection string, or the API cannot create/write the container. The API no longer requests blob public access on create (many accounts forbid it); enable public blob read on the container in Azure Portal if storefront URLs must be anonymous.

## Database

1. Create the database and a SQL login for the API. **Auto-migrations** need permission to create/alter
   tables and indexes (typical Azure SQL connection strings use a user with these rights). Read-only
   logins will fail at startup with a migration error.
2. **Azure App Service (production):** with `ApplyMigrationsOnStartup: true`, you do **not** need to run
   `migrate.sql` by hand after each release. Push to `main`, let the API deploy, and restart (deploy
   restarts the app). On boot, `DatabaseInitializer` runs `MigrateAsync` before serving traffic.
3. **Optional manual path:** generate an idempotent script (`dotnet tool run dotnet-ef migrations script
   --idempotent …`) for review or DR; useful if you turn off auto-migrate.
4. Seeded data: roles (including new ones) are inserted by migrations. Create the first admin with
   `BootstrapAdmin` settings when needed.
5. Backups: enable point-in-time restore (Azure SQL) or scheduled full and log backups.

## Reverse proxy requirements

- Terminate TLS 1.2+ and redirect HTTP to HTTPS. The API also sends HSTS outside Development.
- Forward `X-Forwarded-For` and `X-Forwarded-Proto`, and configure `ReverseProxy__KnownProxies`.
- Route `/api/` to the API and everything else to the SSR server.
- Do not expose `/health/*` publicly. Point the load balancer health probes at
  `/health/live` (liveness) and `/health/ready` (readiness).
- Cache `/*.js`, `/*.css` and `/media/*` at the CDN, which is safe because they are content-hashed.
  Never cache `/api/*` or the HTML of private routes.

## Scaling notes

- Both tiers are stateless and scale horizontally. Before running more than one API instance:
  - Keep **gateway/CDN rate limits** for all routes; SQL store covers auth policies only (Security review F4).
  - Add the SignalR backplane (Redis or Azure SignalR) when real-time features land (Phase 4).
  - Persist Data Protection keys if any feature starts to use them.
- SQL connection pooling is on by default. Transient failures are retried (EF Core
  `EnableRetryOnFailure`, 5 attempts).

## Release checklist

1. CI is green (build, unit, integration, frontend unit, E2E).
2. After deploy, confirm the API started cleanly (migrations run automatically in Production unless disabled).
3. Secrets are present in the secret store: the connection string, the JWT key, the email provider
   settings and, on first deploy only, the admin bootstrap credentials.
4. `Auth__PublicAppUrl` matches the public origin, and HTTPS works end to end. The refresh cookie
   is `Secure` and is not sent over HTTP.
5. Smoke test:
   - Register, then confirm the verification email arrives.
   - Sign in, reload, and confirm you are still signed in.
   - Sign out.
   - Request a password reset and confirm the email arrives.
6. `/health/ready` is healthy on every instance, and the logs show no `No email provider configured`
   warning.

Before pushing workflow changes, run `./scripts/verify-swa-artifacts.sh` from the repo root. It
performs the same build and checks `index.html` and `staticwebapp.config.json` under
`dist/food-commerce-web/browser` so SWA deploy cannot fail the old JSONPath / missing-index errors.

## Azure Static Web Apps + App Service (current GitHub workflows)

The repo ships two Azure workflows on `main`:

| Workflow | Target |
|---|---|
| `main_jaadipickles.yml` | ASP.NET Core API → App Service (e.g. `jaadipickles-….azurewebsites.net`) |
| `azure-static-web-apps-….yml` | Angular **browser** bundle → Static Web App |

The SWA workflow builds with `npm run build`, copies `staticwebapp.config.json` into
`dist/food-commerce-web/browser`, and promotes `index.csr.html` to `index.html` (required by SWA
when using the Angular application builder with SSR). Deploy uses `skip_app_build: true` so Oryx
does not miss the `dist` folder. The config proxies `/api/*` and `/hubs/*` to App Service so the
SPA keeps same-origin `/api/v1` and refresh cookies work.

On the **API** App Service set at least:

- `Auth__PublicAppUrl` — your SWA public URL (custom domain or `*.azurestaticapps.net`)
- `ConnectionStrings__FoodCommerce`, `Jwt__SigningKey`, `FileStorage__*` (or `Media__*`) as above

External URLs in `staticwebapp.config.json` **do not** proxy to App Service. Link the Web App under
SWA **APIs** in Azure Portal (Standard plan). See [AZURE_SWA_API_LINK.md](./AZURE_SWA_API_LINK.md)
and run `./scripts/smoke-azure-prod.sh` after deploy.

## Local development

See the repository [README](../../README.md). `docker-compose.yml` starts SQL Server with
development-only credentials that match `appsettings.Development.json`.
