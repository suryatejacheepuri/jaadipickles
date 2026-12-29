# Local setup

Quick reference after cloning or updating `main`. Default URLs: storefront **http://localhost:4200**, API **http://localhost:5080**.

You need **three** things running: SQL Server (Docker), the API, and the Angular dev server. If any is missing, the home page may load with errors or APIs return connection refused.

## After merge (Windows)

On your dev machine (PowerShell), from the repo root:

```powershell
cd D:\SuryaProjects\jaadipickles
git checkout main
git pull origin main
docker compose up -d sqlserver azurite
```

Wait until SQL is healthy (about 30–60 seconds on first start):

```powershell
docker inspect -f "{{.State.Health.Status}}" jaadi-sql
```

When it prints `healthy`, start the API in this terminal:

```powershell
dotnet run --project backend\FoodCommerce.Api
```

Wait until the log shows the app is listening and migrations have finished, then open a **second** terminal:

```powershell
cd D:\SuryaProjects\jaadipickles\frontend\food-commerce-web
npm ci
npm start
```

Open **http://localhost:4200**. The Angular dev server proxies `/api` to the API on port 5080.

**One-liner health check** (after everything should be running):

```powershell
.\scripts\dev-healthcheck.ps1
```

Prerequisites: Docker Desktop running, .NET SDK 10 (`global.json`), Node.js 22, npm.

### Azure Blob uploads (admin images)

Local default uses **Azurite** via `appsettings.Development.json` (`Media__*` / `docker compose up -d azurite`).

To use your **real Azure Storage** account on the laptop (instead of Azurite), set these in the **same terminal** before `dotnet run` — never commit the connection string:

```powershell
$env:FileStorage__AzureConnectionString = "<your-connection-string>"
$env:FileStorage__AzureContainer = "content"
$env:FileStorage__ContentRootPath = "Content"
$env:FileStorage__MaxFileSizeBytes = "10485760"
dotnet run --project backend\FoodCommerce.Api
```

Or use user secrets from the repo root: `dotnet user-secrets set "FileStorage:AzureConnectionString" "<value>" --project backend\FoodCommerce.Api` (and the other `FileStorage:*` keys).

Uploaded blobs are stored under `Content/catalog/yyyy/MM/…` in the `content` container. Public URLs must match your container’s blob access settings (container public read or CDN).

### Common “app not loading” causes

| Symptom | Likely cause | Fix |
|--------|----------------|-----|
| Browser can’t connect to :4200 | Web dev server not started | `npm start` in `frontend\food-commerce-web` |
| Home page shows “We could not load the storefront” | API down or SQL not ready | Start `docker compose up -d sqlserver`, then `dotnet run` for the API |
| `connection refused` on :5080 | API not running | `dotnet run --project backend\FoodCommerce.Api` from repo root |
| API crashes on startup | SQL not up or wrong password | Ensure `jaadi-sql` is healthy; see `docker-compose.yml` and `appsettings.Development.json` |
| Wrong content / old bugs | Not on latest `main` | `git checkout main; git pull origin main` |
| Opened port 4000 | Production SSR build, not dev | Use **4200** for `npm start`; port 4000 is for `npm run serve:ssr:food-commerce-web` after `ng build` |

## After merge (Linux / macOS / WSL)

```bash
git checkout main && git pull origin main
docker compose up -d sqlserver azurite
# wait: docker inspect -f '{{.State.Health.Status}}' jaadi-sql  →  healthy
dotnet run --project backend/FoodCommerce.Api
```

```bash
cd frontend/food-commerce-web && npm ci && npm start
```

```bash
./scripts/dev-healthcheck.sh
```

For tunnels or remote preview, you can bind the dev server to all interfaces:

```bash
npm start -- --host 0.0.0.0
```

## Verify

- Storefront: `http://localhost:4200` — home page loads (HTTP 200).
- Storefront API (via proxy): `http://localhost:4200/api/v1/storefront/homepage` (HTTP 200).
- API health: `http://localhost:5080/health/live` and `http://localhost:5080/health/ready` (HTTP 200).
- API storefront: `http://localhost:5080/api/v1/storefront/homepage` (HTTP 200).

Development JWT keys and email links are logged by the API; see [README.md](README.md) and [docs/deployment/DEPLOYMENT_GUIDE.md](docs/deployment/DEPLOYMENT_GUIDE.md).