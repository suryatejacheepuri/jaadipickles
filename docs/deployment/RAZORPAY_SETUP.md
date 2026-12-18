# Razorpay setup

Jaadi Pickles uses **server-authoritative payments**: the API creates Razorpay orders, verifies
checkout signatures (HMAC-SHA256), and processes webhooks before an order is marked paid. The
Angular app receives only the **publishable key id** and order id from the API — never the key
secret or webhook secret.

## Modes

| `Razorpay:Mode` | Use |
|---|---|
| `Simulated` (default in Development when secrets are empty) | Local dev and CI. No network calls to Razorpay. E2E uses `POST /api/v1/payments/orders/{id}/complete-simulated`, which runs the same capture pipeline as production verify/webhook. |
| `Test` | Razorpay test dashboard keys. Real `checkout.js` modal against Razorpay test cards. |
| `Live` | Production keys. |

## Configuration (API)

Set via environment variables or secrets manager (never commit values):

| Setting | Environment variable | Description |
|---|---|---|
| Mode | `Razorpay__Mode` | `Simulated`, `Test`, or `Live` |
| Key id | `Razorpay__KeyId` | Public key (`rzp_test_…` or `rzp_live_…`) |
| Key secret | `Razorpay__KeySecret` | Used server-side for order creation and checkout signature verification |
| Webhook secret | `Razorpay__WebhookSecret` | From Razorpay Dashboard → Webhooks |
| API base (optional) | `Razorpay__ApiBaseUrl` | Default `https://api.razorpay.com/v1` |

Example (test mode):

```bash
export Razorpay__Mode=Test
export Razorpay__KeyId=rzp_test_XXXXXXXXXXXX
export Razorpay__KeySecret=your_test_secret
export Razorpay__WebhookSecret=whsec_XXXXXXXXXXXX
```

## Webhook endpoint

Register in the Razorpay dashboard:

- **URL:** `https://<api-host>/api/v1/webhooks/razorpay`
- **Events:** `payment.captured`, `payment.failed` (and refunds if you enable admin refunds)
- **Secret:** match `Razorpay:WebhookSecret`

The API verifies `X-Razorpay-Signature` on every webhook and deduplicates by event id in
`payments.PaymentTransactions.ProviderEventId`.

## Angular / storefront

No Razorpay secrets in the frontend. `checkout.js` is loaded from `https://checkout.razorpay.com/v1/checkout.js`
when mode is `Test` or `Live`. The pay button uses `key` from `CheckoutSessionDto.razorpayKeyId` only.

## Going live checklist

1. Switch `Razorpay__Mode` to `Live` and set live key id/secret/webhook secret.
2. Register the production webhook URL and confirm TLS on the API host.
3. Run a small real payment in staging with live keys before enabling on production traffic.
4. Confirm refunds (admin `POST /api/v1/payments/orders/{orderId}/refunds`) use the same key pair.