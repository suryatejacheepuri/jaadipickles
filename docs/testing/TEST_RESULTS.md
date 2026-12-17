# Test results

Status: **Phase 1.** All four suites were last run on 17 Dec 2026 (IST) on the development VM and passed.
CI runs the same suites on every push. See `.github/workflows/ci.yml` and the PR checks for the latest run.

| Suite | Framework | Tests | Result |
|---|---|---|---|
| Backend unit | xUnit, .NET 10 | 70 | 70 passed |
| Backend integration | xUnit, `WebApplicationFactory`, SQL Server 2022 via Testcontainers | 30 | 30 passed |
| Frontend unit | Vitest (Angular 22 test builder) | 66 | 66 passed |
| End-to-end | Playwright 1.66, desktop (1440x900) and mobile (Pixel 7) projects | 22 (11 x 2) | 22 passed |
| EF Core model check | `dotnet ef migrations has-pending-model-changes` | n/a | No pending changes |

Other checks:

- `dotnet build backend/FoodCommerce.sln -c Release` gives 0 warnings. Warnings are treated as errors.
- `ng build` succeeds, prerenders 5 static routes, and the initial bundle is 358.28 kB raw (97.32 kB transfer).

## What is covered

### Backend unit tests (`tests/FoodCommerce.UnitTests`)

- **Domain** (`UserTests`, `RefreshTokenTests`): identity normalisation, the lockout threshold and window,
  resetting failed attempts, security stamp rotation on password change, the suspended state, refresh token
  rotation within the family lifetime, sibling tokens for the concurrent-refresh grace period, idempotent
  revocation, and single-use expiring security tokens.
- **Application** (`AuthValidationTests`): FluentValidation rules for register, login, forgot-password and
  reset-password, including every password-policy rule and Indian mobile formats.
- **Infrastructure** (`SecurityServicesTests`, `LoggingEmailSenderTests`): PBKDF2 hashing, salting and verification,
  rehash detection, JWT issuing and validation, opaque token hashing, and that the logging email sender never
  writes action links outside Development.

### Backend integration tests (`tests/FoodCommerce.IntegrationTests`)

These run the real API in memory against a real SQL Server container with migrations applied.

- Registration: hashed password, secure refresh cookie and session hint cookie, duplicate email (case-insensitive)
  and duplicate mobile (any format), server-side validation of every field, and mass-assignment protection.
- A race with concurrent registrations for the same email creates exactly one account.
- Login: any email casing, generic failures for a wrong password and an unknown account, lockout after five
  failures (even with the right password), and counter reset on success.
- Sessions: refresh rotation, revoking the whole family on reuse, the concurrent refresh grace period, refresh
  without a cookie or with an unknown one, single-device logout, and that a suspended user cannot refresh.
- Access control: protected endpoints need a valid token, tokens from another signing key are rejected, admin
  role checks work, and the anti-forgery header is required on auth endpoints.
- Recovery: email verification is single-use, resend requires sign-in, forgot-password does not enumerate
  accounts, password reset revokes sessions and is single-use, and forged reset tokens are rejected.
- Platform: login rate limiting (429), security headers, health and readiness against the database, and unknown
  API versions are not served.

### Frontend unit tests (`frontend/food-commerce-web/src/**/*.spec.ts`)

- Validators: email, Indian mobile, the password policy and strength, and matching fields.
- `AuthService`: sign-in keeps the token in memory only, concurrent callers share one refresh, the session is
  restored from the refresh cookie only when the hint cookie exists, and local sign-out happens even if the API
  call fails.
- `authInterceptor`: the bearer token goes to the API but never to third-party URLs, a 401 triggers one refresh
  and retry, failed refresh signs out, and anonymous 401s do not trigger a refresh.
- `safeReturnUrl`: rejects open redirects.
- Login and signup pages: validation messages, focus moving to the first invalid field, server error mapping,
  clearing the password after a failed login, and the in-progress state.

### End-to-end tests (`tests/FoodCommerce.E2ETests/tests/auth.spec.ts`)

Each test runs on both desktop and mobile:

1. A new customer can sign up, see their account, and sign out.
2. The session survives a page reload via the refresh cookie.
3. Sign-in returns to the page that required it.
4. Wrong credentials show one generic message and clear the password.
5. Client-side validation explains every problem before submitting.
6. Registering an existing email shows the server error on the email field.
7. Forgot password always confirms without revealing whether the account exists.
8. Signed-in customers are kept away from the sign-in screen.
9. Password strength feedback updates as the customer types.

The remaining 2 tests (`screenshots.spec.ts`, tagged `@screenshots`) capture the review screenshots of login,
login validation, signup, signup in progress, and signup success.

## How to run

Prerequisites: .NET SDK from `global.json`, Node 22, and Docker (for SQL Server).

```bash
# Backend
dotnet build backend/FoodCommerce.sln -c Release
dotnet test tests/FoodCommerce.UnitTests -c Release --no-build
dotnet test tests/FoodCommerce.IntegrationTests -c Release --no-build   # needs Docker for Testcontainers

# Frontend
cd frontend/food-commerce-web
npm ci
npx ng test --watch=false
npx ng build
```

End-to-end tests need the database, the API and the web app running:

```bash
docker compose up -d sqlserver

# Raise auth rate limits, because the suite creates many accounts from one IP
export RateLimiting__Register__PermitLimit=500
export RateLimiting__Login__PermitLimit=500
export RateLimiting__Sensitive__PermitLimit=500
dotnet run --project backend/FoodCommerce.Api --launch-profile http

# In another terminal
cd frontend/food-commerce-web && npx ng serve --port 4200

# In another terminal
cd tests/FoodCommerce.E2ETests
npm ci && npx playwright install chromium
npx playwright test --grep-invert @screenshots
SCREENSHOT_DIR=./screenshots npx playwright test --grep @screenshots
```

`E2E_BASE_URL` overrides the default `http://localhost:4200`.

## Known gaps

- **Tablet viewport** is not covered by an automated E2E project yet. It has been reviewed manually only against
  the design acceptance criteria.
- **Typing before hydration** (security review F2): the E2E helpers wait for `networkidle` before typing.
  Without that wait, input typed before Angular hydrates can be lost. No test covers this behaviour on very slow
  devices.
- **Real email delivery** is not tested. Tests use the logging email sender because no provider credentials are
  configured.
- **Load and concurrency** testing beyond the targeted race tests is not done yet (see
  [PERFORMANCE_REPORT.md](../performance/PERFORMANCE_REPORT.md)).
- Multi-instance behaviour (shared rate limits, shared Data Protection keys) is not tested.
