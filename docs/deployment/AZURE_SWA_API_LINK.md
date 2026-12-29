# Static Web App + App Service API

## What we verified (production)

| URL | Result |
|-----|--------|
| `https://brave-bay-09f8d9400.6.azurestaticapps.net/` | **200** — Angular `index.html` loads |
| `https://brave-bay-09f8d9400.6.azurestaticapps.net/api/v1/storefront/navigation` | **200 HTML** — SPA shell, **not** the API (proxy not active) |
| `https://jaadipickles-cgftf7d5etdderfy.centralindia-01.azurewebsites.net/health/ready` | **503** — API app not healthy / not running |

The storefront calls **relative** `/api/v1`. That only works when `/api` on the SWA hostname reaches the ASP.NET Core app.

## Why `staticwebapp.config.json` cannot proxy to App Service

`rewrite` in `staticwebapp.config.json` must be **relative to the static app**. Fully qualified URLs (another `azurewebsites.net` host) are ignored; `navigationFallback` then serves `index.html` for `/api/*`.

Supported fix: **link** the Web App as the SWA API backend in Azure (see below).

**Fallback (no SWA Standard / no link yet):** the web app detects `*.azurestaticapps.net` and calls the
App Service API directly (see `resolve-api-base-url.ts`). On the API App Service add:

- `Cors__AllowedOrigins__1` = `https://brave-bay-09f8d9400.6.azurestaticapps.net`

Then redeploy **Static Web Apps** only (frontend). Prefer linking when you can — same-origin cookies
work without cross-site CORS.

## Link App Service to Static Web App

1. Azure Portal → **Static Web App** (`brave-bay-09f8d9400`) → **Settings** → **APIs**.
2. **Link** → Backend type **Web App** → select `jaadipickles` App Service → **Link**.

Requires **Standard** plan for this integration. After linking, `https://<swa>/api/v1/...` is proxied to the same path on App Service.

Microsoft docs: [API support with Azure App Service](https://learn.microsoft.com/en-us/azure/static-web-apps/apis-app-service).

Set on the **API** App Service:

- `Auth__PublicAppUrl` = `https://brave-bay-09f8d9400.6.azurestaticapps.net` (or your custom domain)

## Fix API 503 on App Service

A **503** from `*.azurewebsites.net` means the site is up but the **.NET app is not healthy** (crash on start, missing config, or DB unreachable).

Minimum settings (Configuration → Application settings):

| Name | Notes |
|------|--------|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__FoodCommerce` | Azure SQL `jaadipicklesdevdb`, `Encrypt=True` |
| `Jwt__SigningKey` | Base64, ≥32 bytes (API refuses to start without it) |
| `Auth__PublicAppUrl` | SWA public URL |
| `FileStorage__AzureConnectionString` / container / `ContentRootPath` | Media uploads |
| `WEBSITE_RUN_FROM_PACKAGE` | If deploy uses zip; ensure recent deploy succeeded |

After applying settings: **Restart** the App Service. Run `docs/deployment/azure-sql-migrate.sql` on the database if empty.

Check **Log stream** / **Diagnose and solve problems** if 503 persists.

## One-time catalog data (empty `[]` navigation)

The SQL script does **not** insert demo products. With an empty database:

1. App Service → `Database__SeedCatalogOnStartup` = **`true`**
2. **Save** + **Restart** (no redeploy)
3. Confirm `GET .../api/v1/storefront/navigation` returns JSON categories
4. Set the flag back to **`false`** and restart

The seeder skips if any category already exists.

## Smoke tests (run after link + healthy API)

```bash
SWA=https://brave-bay-09f8d9400.6.azurestaticapps.net
API=https://jaadipickles-cgftf7d5etdderfy.centralindia-01.azurewebsites.net

curl -fsS "$API/health/ready"    # expect 200 Healthy when DB OK
curl -fsS "$SWA/api/v1/storefront/navigation" | head   # expect JSON after SWA link
```

From repo root: `./scripts/smoke-azure-prod.sh` (same checks).