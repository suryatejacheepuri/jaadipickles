# Test results

Status: **Phases 1–8.** Backend **unit** tests were last run on 18 Dec 2026 (IST) on the development VM: **102 passed**. Integration and Playwright suites run in CI (SQL Server service + live stack). See `.github/workflows/ci.yml` and the Phase 8 PR checks for the latest run.

| Suite | Framework | Tests (approx.) | Notes |
|---|---|---|---|
| Backend unit | xUnit, .NET 10 | 102 | Includes `SafeHttpUrlRulesTests`, lockout/`UserTests` updates |
| Backend integration | xUnit, `WebApplicationFactory`, SQL Server 2022 | 36+ | Adds `SecurityHardeningTests`, payment refund/failure cases |
| Frontend unit | Vitest (Angular 22) | 66+ | Unchanged count from Phase 7 |
| End-to-end | Playwright 1.66, desktop + tablet + mobile | prior + `phase8.spec.ts` × 3 projects | SSR security headers, anonymous admin API |
| EF Core model check | `dotnet ef migrations has-pending-model-changes` | n/a | Includes `Phase8SecurityHardening` |
| Dependency scan | `dotnet list package --vulnerable`, `npm audit` | n/a | CI backend + frontend jobs |

## Phase 8 coverage highlights

### Security (`SecurityHardeningTests`)

- Razorpay webhook rejects missing signature (`401`).
- Customer receives `403` on `/admin/orders`.
- Per-email login rate limit returns `429` after configured failures.
- Admin banner rejects `javascript:` image URLs.

### Payments (`CheckoutPaymentTests`)

- Simulated capture, duplicate webhooks, invalid checkout signature (existing).
- Admin refund after simulated payment.
- `payment.failed` webhook accepted with valid HMAC.

### Unit

- `SafeHttpUrlRulesTests` for admin URL policy.
- `VariantPriceRulesTests` theory fixed for .NET 10 / nullable `decimal` inline data.

## How to run

See repository [README.md](../README.md). For integration tests locally you need Docker SQL Server. Raise auth rate limits when running the full suite from one IP (documented in the README).

## Not covered automatically

- Multi-instance soak tests.
- Hosted gateway rate limits.
- Live Razorpay or email provider (simulated / capture modes only).
- Independent penetration test (Phase 9).