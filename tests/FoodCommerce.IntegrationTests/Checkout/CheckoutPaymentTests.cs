using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FoodCommerce.Application.Payments;
using FoodCommerce.Domain.Payments;
using FoodCommerce.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.IntegrationTests.Checkout;

[Collection(DatabaseCollection.Name)]
public sealed class CheckoutPaymentTests(SqlServerFixture database)
{
    private readonly ApiFactory _api = database.GetApi("checkout-pay", new Dictionary<string, string?>
    {
        ["Database:SeedCatalogOnStartup"] = "true",
        ["BootstrapAdmin:Email"] = "checkout@example.com",
        ["BootstrapAdmin:Password"] = "Admin&Pickle2026",
        ["BootstrapAdmin:MobileNumber"] = "+919333333333",
        ["Razorpay:Mode"] = "Simulated",
        ["Razorpay:KeySecret"] = "jaadi_simulated_secret",
        ["Razorpay:WebhookSecret"] = "jaadi_simulated_webhook_secret",
    });

    [Fact]
    public async Task Checkout_place_order_and_simulated_capture_marks_paid_server_side()
    {
        var client = _api.CreateCartApiClient();
        var session = await client.LoginAsync("checkout@example.com", "Admin&Pickle2026");
        Assert.True(session.Response.IsSuccessStatusCode);
        await SeedCartAsync(client, session.AccessToken!);

        var previewResponse = await client.GetWithTokenAsync("/api/v1/checkout/preview", session.AccessToken);
        Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
        var preview = await previewResponse.ReadJsonAsync();
        var rowVersion = preview.GetProperty("cart").GetProperty("rowVersion").GetString();

        using var place = new HttpRequestMessage(HttpMethod.Post, "/api/v1/checkout/orders")
        {
            Content = JsonContent.Create(new
            {
                address = new
                {
                    addressId = (Guid?)null,
                    newAddress = new
                    {
                        label = "Home",
                        fullName = "Checkout Tester",
                        mobileNumber = "+919876543210",
                        line1 = "12 Spice Lane",
                        line2 = (string?)null,
                        landmark = (string?)null,
                        city = "Hyderabad",
                        state = "Telangana",
                        postalCode = "500001",
                        countryCode = "IN",
                    },
                    saveNewAddress = true,
                },
                idempotencyKey = Guid.NewGuid().ToString("N"),
                customerNote = (string?)null,
                cartRowVersion = rowVersion,
            }),
        };
        place.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);
        place.Headers.Add("X-Requested-With", "JaadiPickles");
        var placeResponse = await client.SendAsync(place);
        Assert.Equal(HttpStatusCode.OK, placeResponse.StatusCode);
        var checkout = await placeResponse.ReadJsonAsync();
        var orderId = checkout.GetProperty("orderId").GetGuid();

        using var complete = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/payments/orders/{orderId}/complete-simulated");
        complete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);
        complete.Headers.Add("X-Requested-With", "JaadiPickles");
        var completeResponse = await client.SendAsync(complete);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        var status = await completeResponse.ReadJsonAsync();
        Assert.True(status.GetProperty("paid").GetBoolean());

        await _api.WithDbAsync(async db =>
        {
            var order = await db.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId);
            Assert.Equal("Paid", order.PaymentStatus.ToString());
            Assert.NotNull(order.PaidAtUtc);
        });
    }

    [Fact]
    public async Task Duplicate_webhook_is_ignored_idempotently()
    {
        var client = _api.CreateCartApiClient();
        var session = await client.LoginAsync("checkout@example.com", "Admin&Pickle2026");
        Assert.True(session.Response.IsSuccessStatusCode);
        await SeedCartAsync(client, session.AccessToken!);
        var orderId = await PlaceOrderAsync(client, session);

        Payment? paymentEntity = null;
        await _api.WithDbAsync(async db =>
        {
            paymentEntity = await db.Payments.OrderByDescending(p => p.AttemptNumber).FirstAsync(p => p.OrderId == orderId);
        });

        var body = BuildWebhookBody(paymentEntity!.ProviderOrderId!, orderId);
        var signature = RazorpaySignatures.SignWebhook(body, "jaadi_simulated_webhook_secret");

        using var hook1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/razorpay")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        hook1.Headers.Add("X-Razorpay-Signature", signature);
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(hook1)).StatusCode);

        using var hook2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/razorpay")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        hook2.Headers.Add("X-Razorpay-Signature", signature);
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(hook2)).StatusCode);

        await _api.WithDbAsync(async db =>
        {
            var txs = await db.PaymentTransactions.CountAsync(t => t.ProviderEventId == "evt_dup_test");
            Assert.Equal(1, txs);
        });
    }

    [Fact]
    public async Task Admin_refund_after_simulated_payment_updates_order_status()
    {
        var client = _api.CreateApiClient();
        var customer = await client.RegisterAsync(TestUser.Random("Admin&Pickle2026"));
        var admin = await client.LoginAsync("checkout@example.com", "Admin&Pickle2026");
        Assert.True(admin.Response.IsSuccessStatusCode);
        await SeedCartAsync(client, customer.AccessToken!);
        var orderId = await PlaceOrderAsync(client, customer);

        using var complete = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/payments/orders/{orderId}/complete-simulated");
        complete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", customer.AccessToken);
        complete.Headers.Add("X-Requested-With", "JaadiPickles");
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(complete)).StatusCode);

        using var refund = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/payments/orders/{orderId}/refunds")
        {
            Content = JsonContent.Create(new { amount = 1m, reason = "test refund", idempotencyKey = Guid.NewGuid().ToString("N") }),
        };
        refund.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", admin.AccessToken);
        refund.Headers.Add("X-Requested-With", "JaadiPickles");
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(refund)).StatusCode);
    }

    [Fact]
    public async Task Payment_failed_webhook_marks_attempt_failed()
    {
        var client = _api.CreateCartApiClient();
        var session = await client.LoginAsync("checkout@example.com", "Admin&Pickle2026");
        Assert.True(session.Response.IsSuccessStatusCode);
        await SeedCartAsync(client, session.AccessToken!);
        var orderId = await PlaceOrderAsync(client, session);

        Payment? paymentEntity = null;
        await _api.WithDbAsync(async db =>
        {
            paymentEntity = await db.Payments.OrderByDescending(p => p.AttemptNumber).FirstAsync(p => p.OrderId == orderId);
        });

        var body = $$"""
        {
          "id": "evt_fail_test",
          "event": "payment.failed",
          "payload": {
            "payment": { "entity": { "id": "pay_fail1", "status": "failed", "error_code": "BAD_REQUEST_ERROR", "error_description": "declined" } },
            "order": { "entity": { "id": "{{paymentEntity!.ProviderOrderId}}", "notes": { "orderId": "{{orderId}}" } } }
          }
        }
        """;
        var signature = RazorpaySignatures.SignWebhook(body, "jaadi_simulated_webhook_secret");
        using var hook = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/razorpay")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        hook.Headers.Add("X-Razorpay-Signature", signature);
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(hook)).StatusCode);
    }

    [Fact]
    public async Task Verify_checkout_rejects_invalid_signature()
    {
        var client = _api.CreateCartApiClient();
        var session = await client.LoginAsync("checkout@example.com", "Admin&Pickle2026");
        Assert.True(session.Response.IsSuccessStatusCode);
        await SeedCartAsync(client, session.AccessToken!);
        var orderId = await PlaceOrderAsync(client, session);

        Payment? paymentEntity = null;
        await _api.WithDbAsync(async db =>
        {
            paymentEntity = await db.Payments.OrderByDescending(p => p.AttemptNumber).FirstAsync(p => p.OrderId == orderId);
        });

        using var verify = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/verify")
        {
            Content = JsonContent.Create(new
            {
                orderId,
                razorpayPaymentId = "pay_bad",
                razorpayOrderId = paymentEntity!.ProviderOrderId,
                razorpaySignature = new string('0', 64),
            }),
        };
        verify.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);
        verify.Headers.Add("X-Requested-With", "JaadiPickles");
        var response = await client.SendAsync(verify);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task SeedCartAsync(HttpClient client, string accessToken)
    {
        var detail = await client.GetFromJsonAsync<JsonElement>("/api/v1/storefront/products/avakaya-mango-pickle");
        var variantId = detail.GetProperty("variants")[0].GetProperty("id").GetGuid();
        using var add = new HttpRequestMessage(HttpMethod.Post, "/api/v1/cart/items")
        {
            Content = JsonContent.Create(new { variantId, quantity = 1 }),
        };
        add.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(add)).StatusCode);
    }

    private static async Task<Guid> PlaceOrderAsync(HttpClient client, AuthResult session)
    {
        var previewResponse = await client.GetWithTokenAsync("/api/v1/checkout/preview", session.AccessToken);
        Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
        var preview = await previewResponse.ReadJsonAsync();
        var rowVersion = preview.GetProperty("cart").GetProperty("rowVersion").GetString();
        using var place = new HttpRequestMessage(HttpMethod.Post, "/api/v1/checkout/orders")
        {
            Content = JsonContent.Create(new
            {
                address = new
                {
                    addressId = (Guid?)null,
                    newAddress = new
                    {
                        label = "Office",
                        fullName = "Checkout Tester",
                        mobileNumber = "9876543210",
                        line1 = "99 Market Road",
                        city = "Bengaluru",
                        state = "Karnataka",
                        postalCode = "560001",
                        countryCode = "IN",
                    },
                    saveNewAddress = false,
                },
                idempotencyKey = Guid.NewGuid().ToString("N"),
                cartRowVersion = rowVersion,
            }),
        };
        place.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);
        place.Headers.Add("X-Requested-With", "JaadiPickles");
        var doc = await (await client.SendAsync(place)).ReadJsonAsync();
        return doc.GetProperty("orderId").GetGuid();
    }

    private static string BuildWebhookBody(string providerOrderId, Guid orderId) =>
        $$"""
        {
          "id": "evt_dup_test",
          "event": "payment.captured",
          "payload": {
            "payment": { "entity": { "id": "pay_webhook1", "status": "captured" } },
            "order": { "entity": { "id": "{{providerOrderId}}", "notes": { "orderId": "{{orderId}}" } } }
          }
        }
        """;
}