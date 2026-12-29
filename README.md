# Jaadi Pickles

A food-commerce platform for homemade pickles, podis, traditional snacks and other food products.
It pairs an Angular SSR storefront with an ASP.NET Core (.NET 10) API on SQL Server.

> **Status:** Full platform on `main` (storefront, admin, cart, checkout, orders, SEO, E2E). See
> [docs/IMPLEMENTATION_STATUS.md](docs/IMPLEMENTATION_STATUS.md) for credentials and deployment gaps.

### After merge (Windows quick start)

Copy-paste steps for **D:\\SuryaProjects\\jaadipickles**: see [LOCAL_SETUP.md — After merge (Windows)](LOCAL_SETUP.md#after-merge-windows).

## Repository layout

| Path | What it is |
|---|---|
| `frontend/food-commerce-web` | Angular 22 standalone app with SSR, signals and zoneless change detection |
| `backend/FoodCommerce.sln` | .NET 10 Clean Architecture solution: `Api`, `Application`, `Domain`, `Infrastructure` |
| `tests/FoodCommerce.UnitTests` | xUnit unit tests |
| `tests/FoodCommerce.IntegrationTests` | xUnit API tests against real SQL Server (Testcontainers) |
| `tests/FoodCommerce.E2ETests` | Playwright browser tests (desktop and mobile) |
| `docs/` | Architecture, database, API, design system, security, testing, performance, deployment |

## Prerequisites

- .NET SDK 10.0.100 or later (`global.json`)
- Node.js 22 and npm
- Docker, for SQL Server locally and for the integration tests

## Run locally

```bash
# 1. Database (SQL Server 2022 in Docker; dev-only credentials)
docker compose up -d sqlserver

# 2. API on http://localhost:5080 (applies migrations on startup in Development)
dotnet run --project backend/FoodCommerce.Api

# 3. Web app on http://localhost:4200 (proxies /api to the API)
cd frontend/food-commerce-web
npm ci
npm start
```

In Development the API generates a temporary JWT signing key, and emails (verification and
password-reset links) are written to the API log instead of being sent.

## Tests

```bash
dotnet test backend/FoodCommerce.sln               # unit + integration (needs Docker)
cd frontend/food-commerce-web && npx ng test --watch=false
cd tests/FoodCommerce.E2ETests && npm ci && npx playwright install chromium && npx playwright test
```

The E2E tests expect the API and web app to be running (steps 2 and 3 above). Run the API with
higher rate limits for repeated runs; see [docs/testing/TEST_RESULTS.md](docs/testing/TEST_RESULTS.md).

## Documentation

- [Architecture](docs/architecture/ARCHITECTURE.md)
- [Database design](docs/database/DATABASE_DESIGN.md)
- [API documentation](docs/api/API_DOCUMENTATION.md)
- [Design system and visual acceptance criteria](docs/design/DESIGN_SYSTEM.md)
- [Security review](docs/security/SECURITY_REVIEW.md)
- [Test results](docs/testing/TEST_RESULTS.md)
- [Performance report](docs/performance/PERFORMANCE_REPORT.md)
- [Deployment guide](docs/deployment/DEPLOYMENT_GUIDE.md)
- [Implementation status](docs/IMPLEMENTATION_STATUS.md)
