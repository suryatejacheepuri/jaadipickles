# Local setup

Quick reference after cloning or updating `main`. Default URLs: storefront **http://localhost:4200**, API **http://localhost:5080**.

## After merge (Windows)

On your dev machine (PowerShell), from the repo root:

```powershell
cd D:\SuryaProjects\jaadipickles
git checkout main
git pull origin main
docker compose up -d
dotnet run --project backend\FoodCommerce.Api
```

In a **second** terminal:

```powershell
cd D:\SuryaProjects\jaadipickles\frontend\food-commerce-web
npm ci
npm start
```

Open **http://localhost:4200**. The Angular dev server proxies `/api` to the API on port 5080.

Prerequisites: Docker Desktop, .NET SDK 10 (`global.json`), Node.js 22, npm.

## After merge (Linux / macOS / WSL)

```bash
git checkout main && git pull origin main
docker compose up -d
dotnet run --project backend/FoodCommerce.Api
```

```bash
cd frontend/food-commerce-web && npm ci && npm start
```

## Verify

- Storefront: `http://localhost:4200` — home page loads (HTTP 200).
- API health: `http://localhost:5080/health/live` and `http://localhost:5080/health/ready` (HTTP 200).

Development JWT keys and email links are logged by the API; see [README.md](README.md) and [docs/deployment/DEPLOYMENT_GUIDE.md](docs/deployment/DEPLOYMENT_GUIDE.md).