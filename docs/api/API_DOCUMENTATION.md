# API documentation

Base URL: `/api/v1`. The version is part of the URL path. Responses advertise supported versions in
`api-supported-versions`. In Development, an OpenAPI document is served at `/openapi/v1.json`.

This document covers the endpoints that exist today (Phase 1). Catalogue, cart, checkout, payment
and order endpoints are added in later phases (see [Implementation status](../IMPLEMENTATION_STATUS.md)).

## Conventions

- **JSON** with camelCase properties. Unknown properties are ignored; request records only bind the
  fields listed below (no mass assignment of roles, flags or ids).
- **Errors** follow RFC 9457 (`application/problem+json`):

  ```json
  {
    "title": "One or more fields are invalid.",
    "status": 400,
    "code": "validation_failed",
    "errors": { "email": ["Enter a valid email address."] },
    "traceId": "0HNQSC3EDPDUP:00000001"
  }
  ```

  `code` is stable and machine-readable; `title` is safe to show to users; `errors` maps request field
  names to messages; `traceId` correlates with server logs. Unexpected failures return `500` with a
  generic message and never include exception details.
- **Authentication**: `Authorization: Bearer <accessToken>`. Every endpoint requires authentication
  unless marked *anonymous* below.
- **CSRF header**: every `/auth/*` endpoint requires `X-Requested-With: JaadiPickles`. Requests
  without it are rejected with `400` (`security.csrf_header_missing`).
- **Correlation**: send `X-Correlation-ID` to trace a request; the API echoes it (or a generated id).
- **Caching**: auth and account responses are `Cache-Control: no-store`.
- **Rate limits** (per client IP, fixed window, configurable under `RateLimiting`): exceeding them
  returns `429` with `Retry-After` (seconds) and code `rate_limited`.

  | Policy | Default | Applies to |
  |---|---|---|
  | Global | 600 / minute | every request |
  | Login | 10 / minute | `POST /auth/login` |
  | Register | 5 / 10 minutes | `POST /auth/register` |
  | Refresh | 30 / minute | `POST /auth/refresh`, `POST /auth/logout` |
  | Sensitive | 5 / 15 minutes | verify email, resend verification, forgot and reset password |

## Session model

| Credential | Where it lives | Lifetime |
|---|---|---|
| Access token (JWT, HS256) | Response body; the SPA keeps it in memory only | 15 minutes |
| Refresh token | `__Secure-jp_refresh` cookie: `HttpOnly; Secure; SameSite=Strict; Path=/api/v1/auth` | 7 days, rotated on every use; family capped at 30 days |
| Session hint | `jp_has_session=1` cookie: script-readable, `Secure; SameSite=Strict; Path=/`; carries no secret | Same as refresh token |

Access-token claims: `sub` (user id), `email`, `name`, `email_verified`, `role` (one per role),
`jti`, `iss`, `aud`, `exp`.

### `AuthResponse`

```json
{
  "accessToken": "eyJhbGciOi...",
  "accessTokenExpiresAt": "2026-12-17T17:42:10.123+00:00",
  "user": {
    "id": "8b0c2f5e-...",
    "fullName": "Asha Rao",
    "email": "asha@example.com",
    "mobileNumber": "+919876543210",
    "emailVerified": false,
    "roles": ["Customer"]
  }
}
```

## Endpoints

### `POST /auth/register` (anonymous)

Creates a customer account, signs it in and emails a verification link.

```json
{
  "fullName": "Asha Rao",
  "email": "asha@example.com",
  "mobileNumber": "98765 43210",
  "password": "Mango&Chilli42",
  "confirmPassword": "Mango&Chilli42"
}
```

Validation (server-authoritative):

- `fullName`: 2–100 characters; letters, spaces, `.` `'` `-` only.
- `email`: valid address, at most 254 characters. It is case-insensitive and unique.
- `mobileNumber`: an Indian mobile number (`6`–`9` followed by 9 digits). It may be prefixed with
  `+91`, `91` or `0`, with spaces or dashes. It is stored as `+91XXXXXXXXXX` and must be unique.
- `password`: the password policy is:
  - 10–128 characters.
  - At least one uppercase letter, one lowercase letter, one digit and one symbol.
  - No character repeated 4 or more times in a row.
  - Must not contain the email's local part.
- `confirmPassword`: must equal `password`.

| Status | Meaning |
|---|---|
| `201` | `AuthResponse` + refresh and hint cookies |
| `400` | `validation_failed` with field `errors` |
| `409` | `auth.email_taken` or `auth.mobile_taken`, with the field in `errors` (also when two sign-ups race) |
| `429` | rate limited |

### `POST /auth/login` (anonymous)

```json
{ "email": "asha@example.com", "password": "Mango&Chilli42" }
```

| Status | Meaning |
|---|---|
| `200` | `AuthResponse` + cookies |
| `400` | `validation_failed` (missing fields) |
| `401` | `auth.invalid_credentials`: one generic message for unknown email or wrong password |
| `403` | `auth.account_disabled`: suspended or deactivated (only after a correct password) |
| `423` | `auth.account_locked`: 5 consecutive failures lock the account for 15 minutes |
| `429` | rate limited |

### `POST /auth/refresh` (anonymous, cookie)

No body. Uses the refresh cookie and rotates it.

| Status | Meaning |
|---|---|
| `200` | `AuthResponse` + rotated cookie |
| `401` | `auth.invalid_refresh_token`: missing, expired or revoked. The cookies are cleared. Reusing an already-rotated token revokes the whole session family. |

### `POST /auth/logout` (anonymous, cookie)

Revokes the current refresh token and clears both cookies. Always `204`, even without a cookie
(idempotent).

### `POST /auth/verify-email` (anonymous)

```json
{ "token": "<token from the email link>" }
```

`204` on success. `400` with `auth.invalid_or_expired_token` when the token is unknown, expired or
already used. Tokens are valid for 24 hours and are single-use.

### `POST /auth/resend-verification` (authenticated)

`202`. A new link is emailed if the address is not yet verified. Earlier unexpired links stay
valid until they expire or one of them is used.

### `POST /auth/forgot-password` (anonymous)

```json
{ "email": "asha@example.com" }
```

Always `202` for a well-formed email, whether or not an account exists (no account enumeration).
Reset links are valid for 1 hour.

### `POST /auth/reset-password` (anonymous)

```json
{ "token": "<token>", "password": "New&Password42", "confirmPassword": "New&Password42" }
```

`204` on success; the password is changed, the security stamp rotated, every refresh token revoked
and any lockout cleared. `400` for policy violations or `auth.invalid_or_expired_token`.

### `GET /account/me` (authenticated)

Returns the current user's profile (`AuthResponse.user` shape). `401` without a valid access token.

### `GET /admin/system/status` (role `Admin`)

Minimal admin-only endpoint that proves role-based authorization end to end. `403` for authenticated
non-admins.

### Health (anonymous, unversioned)

- `GET /health/live`: the process is running.
- `GET /health/ready`: the database is reachable.

## Email links

Links point at the web app (`Auth:PublicAppUrl`):

- `{PublicAppUrl}/auth/verify-email?token=...`
- `{PublicAppUrl}/auth/reset-password?token=...`

The web app posts the token to the API. Server-side rendering never consumes tokens, because those
routes are client-rendered.
