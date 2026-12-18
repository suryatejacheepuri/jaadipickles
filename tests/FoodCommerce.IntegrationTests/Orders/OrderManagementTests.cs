using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FoodCommerce.IntegrationTests.Infrastructure;

namespace FoodCommerce.IntegrationTests.Orders;

[Collection(DatabaseCollection.Name)]
public sealed class OrderManagementTests(SqlServerFixture database)
{
    private const string AdminPassword = "Admin&Pickle2026";

    private readonly ApiFactory _api = database.GetApi("orders-mgmt", new Dictionary<string, string?>
    {
        ["Database:SeedCatalogOnStartup"] = "true",
        ["BootstrapAdmin:Email"] = "orders.admin@example.com",
        ["BootstrapAdmin:Password"] = AdminPassword,
        ["BootstrapAdmin:MobileNumber"] = "+919444444444",
        ["Razorpay:Mode"] = "Simulated",
        ["Razorpay:KeySecret"] = "jaadi_simulated_secret",
    });

    [Fact]
    public async Task Customer_sees_only_own_orders()
    {
        var client = _api.CreateCartApiClient();
        var alice = await client.RegisterAsync(TestUser.Random(AdminPassword));
        var bob = await client.RegisterAsync(TestUser.Random(AdminPassword));

        var aliceOrder = await PlacePaidOrderAsync(client, alice.AccessToken!);
        await PlacePaidOrderAsync(client, bob.AccessToken!);

        using var listAlice = await client.GetWithTokenAsync("/api/v1/account/orders", alice.AccessToken);
        Assert.Equal(HttpStatusCode.OK, listAlice.StatusCode);
        var alicePage = await listAlice.ReadJsonAsync();
        Assert.Equal(1, alicePage.GetProperty("items").GetArrayLength());

        using var peekBob = await client.GetWithTokenAsync($"/api/v1/account/orders/{aliceOrder}", bob.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, peekBob.StatusCode);
    }

    [Fact]
    public async Task Paid_order_gets_delivery_estimate_on_capture()
    {
        var client = _api.CreateCartApiClient();
        var user = await client.RegisterAsync(TestUser.Random(AdminPassword));
        var orderId = await PlacePaidOrderAsync(client, user.AccessToken!);

        using var detail = await client.GetWithTokenAsync($"/api/v1/account/orders/{orderId}", user.AccessToken);
        var body = await detail.ReadJsonAsync();
        Assert.NotNull(body.GetProperty("summary").GetProperty("estimatedDeliveryDate").GetString());
    }

    [Fact]
    public async Task Admin_updates_tracking_and_customer_sees_it()
    {
        var client = _api.CreateCartApiClient();
        var customer = await client.RegisterAsync(TestUser.Random(AdminPassword));
        var admin = await client.LoginAsync("orders.admin@example.com", AdminPassword);
        Assert.Equal(HttpStatusCode.OK, admin.Response.StatusCode);
        var orderId = await PlacePaidOrderAsync(client, customer.AccessToken!);

        var adminDetail = await (await client.GetWithTokenAsync($"/api/v1/admin/orders/{orderId}", admin.AccessToken)).ReadJsonAsync();
        var rowVersion = ReadRowVersion(adminDetail.GetProperty("rowVersion"));
        await AdvanceToShippedAsync(
            client,
            admin.AccessToken!,
            orderId,
            rowVersion,
            carrier: "BlueDart",
            trackingNumber: "BD123456789",
            trackingUrl: "https://example.com/track/BD123456789",
            note: "Dispatched from Hyderabad");

        using var customerDetail = await client.GetWithTokenAsync($"/api/v1/account/orders/{orderId}", customer.AccessToken);
        var summary = (await customerDetail.ReadJsonAsync()).GetProperty("summary");
        Assert.Equal("BD123456789", summary.GetProperty("trackingNumber").GetString());
    }

    [Fact]
    public async Task Customer_cannot_cancel_shipped_order()
    {
        var client = _api.CreateCartApiClient();
        var customer = await client.RegisterAsync(TestUser.Random(AdminPassword));
        var admin = await client.LoginAsync("orders.admin@example.com", AdminPassword);
        Assert.Equal(HttpStatusCode.OK, admin.Response.StatusCode);
        var orderId = await PlacePaidOrderAsync(client, customer.AccessToken!);

        var adminDetail = await (await client.GetWithTokenAsync($"/api/v1/admin/orders/{orderId}", admin.AccessToken)).ReadJsonAsync();
        var rowVersion = ReadRowVersion(adminDetail.GetProperty("rowVersion"));
        await AdvanceToShippedAsync(client, admin.AccessToken!, orderId, rowVersion);

        using var cancel = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/account/orders/{orderId}/cancel")
        {
            Content = JsonContent.Create(new { reason = "Too late" }),
        };
        cancel.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", customer.AccessToken);
        cancel.Headers.Add("X-Requested-With", "JaadiPickles");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(cancel)).StatusCode);
    }

    private static async Task<Guid> PlacePaidOrderAsync(HttpClient client, string accessToken)
    {
        await SeedCartAsync(client, accessToken);

        var preview = await (await client.GetWithTokenAsync("/api/v1/checkout/preview", accessToken)).ReadJsonAsync();
        var cartRowVersion = preview.GetProperty("cart").GetProperty("rowVersion").GetString();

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
                        fullName = "Order Tester",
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
                cartRowVersion,
            }),
        };
        place.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        place.Headers.Add("X-Requested-With", "JaadiPickles");
        var checkout = await (await client.SendAsync(place)).ReadJsonAsync();
        var orderId = checkout.GetProperty("orderId").GetGuid();

        using var complete = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/payments/orders/{orderId}/complete-simulated");
        complete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        complete.Headers.Add("X-Requested-With", "JaadiPickles");
        await client.SendAsync(complete);
        return orderId;
    }

    private static async Task AdvanceToShippedAsync(
        HttpClient client,
        string adminToken,
        Guid orderId,
        byte[] rowVersion,
        string? carrier = null,
        string? trackingNumber = null,
        string? trackingUrl = null,
        string? note = null)
    {
        rowVersion = await UpdateFulfilmentAsync(client, adminToken, orderId, "Processing", rowVersion);
        rowVersion = await UpdateFulfilmentAsync(client, adminToken, orderId, "Packed", rowVersion);
        await UpdateFulfilmentAsync(
            client,
            adminToken,
            orderId,
            "Shipped",
            rowVersion,
            carrier,
            trackingNumber,
            trackingUrl,
            note);
    }

    private static async Task<byte[]> UpdateFulfilmentAsync(
        HttpClient client,
        string adminToken,
        Guid orderId,
        string status,
        byte[] rowVersion,
        string? carrier = null,
        string? trackingNumber = null,
        string? trackingUrl = null,
        string? note = null)
    {
        using var update = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/orders/{orderId}/fulfilment")
        {
            Content = JsonContent.Create(new
            {
                status,
                note,
                carrier,
                trackingNumber,
                trackingUrl,
                rowVersion,
            }),
        };
        update.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
        update.Headers.Add("X-Requested-With", "JaadiPickles");
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(update)).StatusCode);
        var adminDetail = await (await client.GetWithTokenAsync($"/api/v1/admin/orders/{orderId}", adminToken)).ReadJsonAsync();
        return ReadRowVersion(adminDetail.GetProperty("rowVersion"));
    }

    private static byte[] ReadRowVersion(JsonElement element) =>
        element.ValueKind == JsonValueKind.String
            ? Convert.FromBase64String(element.GetString()!)
            : element.EnumerateArray().Select(b => (byte)b.GetInt32()).ToArray();

    private static async Task SeedCartAsync(HttpClient client, string accessToken)
    {
        var detail = await client.GetFromJsonAsync<JsonElement>("/api/v1/storefront/products/avakaya-mango-pickle");
        var variantId = detail.GetProperty("variants")[0].GetProperty("id").GetGuid();
        using var add = new HttpRequestMessage(HttpMethod.Post, "/api/v1/cart/items")
        {
            Content = JsonContent.Create(new { variantId, quantity = 1 }),
        };
        add.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        add.Headers.Add("X-Requested-With", "JaadiPickles");
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(add)).StatusCode);
    }
}