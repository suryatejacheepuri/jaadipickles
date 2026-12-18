# Security review

Scope: **Phases 1–8** (authentication through payments, admin catalog URLs, SSR headers, rate
limiting and lockout hardening). This is a self-review against OWASP ASVS 4.0 (levels 1–2) and the
OWASP Top 10 (2021). It is **not** an independent penetration test (Phase 9).

Last updated: 2026-12-18.

## Summary

| Severity | Open | Notes |
|---|---|---|
| Critical | 0 | |
| High | 0 | One high finding (reset links could be logged in production) was found and fixed during this review. |
| Medium | 0 | Former F3/F4 mitigated in Phase 8 (see findings table). Residual abuse risk is accepted with monitoring. |
| Low / accepted | 5 | See [Accepted risks](#accepted-risks). |

## Controls implemented

### Credentials

- **Hashing**: passwords are hashed with PBKDF2-HMAC-SHA512, 210,000 iterations, 128-bit salt,
  using the ASP.NET Core Identity v3 format. The iteration count is configurable, and old hashes are
  upgraded on the next successful sign-in.
- **Policy** (enforced on the server, mirrored in the UI):
  - 10–128 characters with upper and lower case letters, a digit and a symbol.
  - No run of 4 or more identical characters.
  - Must not contain the email's local part.
- **Storage**: no plain-text password, refresh token, verification token or reset token is ever
  stored. Tokens are random (384-bit refresh, 256-bit security tokens) and stored only as SHA-256
  hashes. *Tested:* `Register_creates_customer_with_hashed_password_and_secure_refresh_cookie`
  asserts the stored password hash and refresh-token hash differ from the secrets.

### Sessions

- Access tokens are 15-minute JWTs signed with HS256. The signing key must be at least 256 bits and
  is required outside Development; startup fails without it.
- Validation checks issuer, audience, lifetime and signature, with a clock skew of 30 seconds.
- `MapInboundClaims=false`, so claims are not silently renamed.
- The refresh token is sent only as a cookie: `__Secure-` prefix, `HttpOnly`, `Secure`,
  `SameSite=Strict`, `Path=/api/v1/auth`. It never appears in a response body.
- **Rotation**: every refresh rotates the token. Reuse of a rotated token revokes the whole family
  and is audited as `auth.refresh_token_reuse_detected`. A 15-second grace window tolerates concurrent tabs.
- **Lifetime cap**: a family has an absolute lifetime of 30 days.
- **Revocation**: logout revokes the token, and a password reset revokes all of the user's tokens.
- **SPA storage**: the access token is held in memory only. The E2E test asserts that no JWT is in
  `localStorage` or `sessionStorage`.

### Brute force and abuse

- 5 consecutive failed sign-ins lock the account for 15 minutes (`423`).
- Per-IP rate limits apply to login, registration, refresh and recovery endpoints (`429` with
  `Retry-After`), plus a global limit.
- Unknown-email sign-ins perform a dummy PBKDF2 verification so timing matches a wrong password.
- Wrong-password and unknown-email attempts return the same message. Forgot-password always
  returns `202`.

### CSRF

Cookie-authenticated endpoints sit only under `/api/v1/auth` and use a `SameSite=Strict` cookie.
They also require the custom header `X-Requested-With: JaadiPickles`, and CORS allows only the
configured origins. Data endpoints use bearer tokens, which browsers do not attach automatically.

### Authorization

- A fallback policy requires authentication everywhere unless an endpoint opts out explicitly.
- Role policies (`Admin`, `CatalogManagement`, `OrderManagement`) apply to admin areas. *Tested:*
  customers get `403` on the admin endpoint; a bootstrapped admin gets `200`.
- Angular guards are UX only.

### Mass assignment

Requests bind to dedicated records containing only user-editable fields. Role, status, verification
flags and ids are never bound. *Tested:* `Register_ignores_mass_assigned_fields`.

### Input validation and injection

- FluentValidation runs on every request model.
- EF Core parameterizes every query, and there is no raw SQL in application code.
- Angular escapes interpolated values by default.
- The only `bypassSecurityTrustHtml` is in the icon component, and it is fed only from a static map
  plus numeric inputs.

### Transport and headers

| Header or setting | Value |
|---|---|
| HSTS | Enabled outside Development |
| `X-Content-Type-Options` | `nosniff` |
| `X-Frame-Options` | `DENY` |
| `Referrer-Policy` | `no-referrer` |
| `Cross-Origin-Resource-Policy` | `same-site` |
| `Content-Security-Policy` (API responses) | `default-src 'none'; frame-ancestors 'none'` |
| `Cache-Control` (auth and account responses) | `no-store` |

Compression is disabled for auth responses to avoid BREACH-style attacks.

### Error handling and logging

- Global exception handler returns a generic problem with a trace id and no stack traces.
- Logs are structured (Serilog) with correlation ids. Passwords and tokens are never logged.
- Audit log rows record registration, sign-in success and failure, lockout, refresh-token reuse,
  logout, password reset and email verification, with IP and user agent.

### Secrets

- No production secrets are in source. Production config has an empty `Jwt:SigningKey` and
  connection string; they are supplied by environment variables or a secret store (see
  [Deployment guide](../deployment/DEPLOYMENT_GUIDE.md)).
- In Development, an ephemeral random JWT key is generated at startup.

### Dependencies

All packages are pinned via central package management. Transitive pinning lifts
`Microsoft.Bcl.Cryptography` to 10.0.16 (advisory GHSA-jhxf-6qff-p2jg), and `npm audit` reported
0 vulnerabilities for the E2E project.

## Findings from this review

| # | Finding | Severity | Status |
|---|---|---|---|
| F1 | Without an email provider, the fallback `LoggingEmailSender` would have written verification and **password-reset links** (bearer credentials) to production logs. | High | **Fixed**: links are logged only in Development; elsewhere a warning without the link is logged. Unit tests cover both modes. |
| F2 | Server-rendered auth pages: typing before hydration finished could leave the form model empty, so a submit was rejected as "required" even though text was visible. Usability, not security. | Low | Open, tracked in [Implementation status](../IMPLEMENTATION_STATUS.md). |
| F3 | Account lockout denial of service (known email). | Medium | **Mitigated (Phase 8)**: progressive lockout length, exponential failure delays, per-email login rate limit, and lockout suppression after `MaxLockoutsPerRollingDay` (audit `lockoutSuppressed`). *Tested:* `SecurityHardeningTests.Login_is_rate_limited_per_email_across_requests`. CAPTCHA/email unlock remain future options. |
| F4 | Per-instance rate limits. | Medium | **Mitigated (Phase 8)**: SQL-backed auth limits when `RateLimiting:UseSqlServerStore=true` (Production default). Gateway/CDN limits still **required** for global traffic and non-auth routes — see [Deployment guide](../deployment/DEPLOYMENT_GUIDE.md). |

## Accepted risks

1. **Access tokens can't be revoked** before they expire (up to 15 minutes after logout or a password
   reset). This is the standard trade-off of stateless JWTs; the short lifetime bounds it.
2. **Account existence is observable** in two places:
   - Registration returns `409 auth.email_taken` / `auth.mobile_taken`. Sign-up UX requires this.
   - A locked account returns `423` instead of `401`, telling an attacker the account exists after
     5 attempts.

   Both are rate limited. Login and forgot-password responses do not reveal existence.
3. **Session hint cookie** `jp_has_session` is readable by scripts. It contains only `1` and grants
   nothing; it exists to avoid a refresh call for anonymous visitors.
4. **Development credentials in source**: `appsettings.Development.json` and `docker-compose.yml`
   contain the local SQL Server password `Jaadi_Dev_Passw0rd!`. It applies only to a disposable local
   container, must never be reused, and is not read outside the Development environment.
5. **ASP.NET Core Data Protection keys** are not persisted. The API does not currently use Data
   Protection (no cookie authentication or antiforgery tokens), so this has no effect today. Persist
   the keys before adding any feature that uses it.

## Phase 8 additions

- **Distributed auth rate limits**: `platform.RateLimitCounters` + optional SQL store; per-email login partition.
- **Lockout abuse controls**: progressive duration, failure delays, rolling lockout budget.
- **Admin URL validation**: blocks dangerous schemes on catalogue media and banner links.
- **SSR CSP** and companion headers on the Angular server.
- **CI dependency checks**: `dotnet list package --vulnerable`, `npm audit --audit-level=high`.

## Still not production-grade without deployment evidence

- Binary **file uploads** (images are URL references only).
- **CAPTCHA** on auth (not implemented; email rate limits and delays used instead).
- **Independent penetration test** (Phase 9).
- Hosted **WAF/gateway** rate limits and SignalR backplane when horizontally scaled.
