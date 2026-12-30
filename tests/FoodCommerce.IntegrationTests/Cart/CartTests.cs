using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FoodCommerce.Domain.Platform;
using FoodCommerce.IntegrationTests.Catalog;
using FoodCommerce.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.IntegrationTests.Cart;

[Collection(DatabaseCollection.Name)]
public sealed class CartTests(SqlServerFixture database)
{
    private readonly ApiFactory _api = database.GetApi("cart-flow", new Dictionary<string, string?>
    {
        ["Database:SeedCatalogOnStartup"] = "true",
        ["BootstrapAdmin:Email"] = "admin.catalog@test.com",
        ["BootstrapAdmin:Password"] = "Admin&Pickle2026",
        ["BootstrapAdmin:MobileNumber"] = "+919222222222",
    });

    [Fact]
    public async Task Add_update_and_remove_cart_item_uses_server_prices()
    {
        var client = _api.CreateApiClient();
        var detail = await client.GetFromJsonAsync<JsonElement>("/api/v1/storefront/products/avakaya-mango-pickle");
        var variantId = detail.GetProperty("variants")[0].GetProperty("id").GetGuid();

        using var add = new HttpRequestMessage(HttpMethod.Post, "/api/v1/cart/items")
        {
            Content = JsonContent.Create(new { variantId, quantity = 2 }),
        };
        add.Headers.Add("X-Requested-With", "JaadiPickles");
        var addResponse = await client.SendAsync(add);
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
        var guestCartCookie = addResponse.GuestCartCookieHeader();
        var cart = await addResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, cart.GetProperty("itemCount").GetInt32());
        var lineId = cart.GetProperty("lines")[0].GetProperty("id").GetGuid();
        var rowVersion = cart.GetProperty("rowVersion").GetString();
        Assert.True(cart.GetProperty("totals").GetProperty("grandTotal").GetDecimal() > 0);

        using var patch = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/cart/items/{lineId}")
        {
            Content = JsonContent.Create(new { quantity = 1, rowVersion }),
        };
        patch.Headers.Add("X-Requested-With", "JaadiPickles");
        patch.WithGuestCartCookie(guestCartCookie);
        var patchResponse = await client.SendAsync(patch);
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        var patchedCart = await patchResponse.Content.ReadFromJsonAsync<JsonElement>();
        rowVersion = patchedCart.GetProperty("rowVersion").GetString();

        using var delete = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/cart/items/{lineId}")
        {
            Content = JsonContent.Create(new { rowVersion }),
        };
        delete.Headers.Add("X-Requested-With", "JaadiPickles");
        delete.WithGuestCartCookie(guestCartCookie);
        var deleteResponse = await client.SendAsync(delete);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        var empty = await deleteResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, empty.GetProperty("itemCount").GetInt32());
    }

    [Fact]
    public async Task Guest_cart_header_identifies_cart_without_cookie()
    {
        var client = _api.CreateApiClient();
        var detail = await client.GetFromJsonAsync<JsonElement>("/api/v1/storefront/products/avakaya-mango-pickle");
        var variantId = detail.GetProperty("variants")[0].GetProperty("id").GetGuid();

        using var add = new HttpRequestMessage(HttpMethod.Post, "/api/v1/cart/items")
        {
            Content = JsonContent.Create(new { variantId, quantity = 1 }),
        };
        add.Headers.Add("X-Requested-With", "JaadiPickles");
        var addResponse = await client.SendAsync(add);
        var cart = await addResponse.Content.ReadFromJsonAsync<JsonElement>();
        var guestId = cart.GetProperty("guestSessionId").GetGuid();
        Assert.NotEqual(Guid.Empty, guestId);

        using var patch = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/cart/items/{cart.GetProperty("lines")[0].GetProperty("id").GetGuid()}")
        {
            Content = JsonContent.Create(new { quantity = 2, rowVersion = cart.GetProperty("rowVersion").GetString() }),
        };
        patch.Headers.Add("X-Requested-With", "JaadiPickles");
        patch.AttachGuestCartHeader(guestId);
        var patchResponse = await client.SendAsync(patch);
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        var patched = await patchResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, patched.GetProperty("lines")[0].GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task Price_change_surfaces_as_cart_issue_until_acknowledged()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        var detail = await client.GetFromJsonAsync<JsonElement>("/api/v1/storefront/products/avakaya-mango-pickle");
        var variantId = detail.GetProperty("variants")[0].GetProperty("id").GetGuid();

        using var add = new HttpRequestMessage(HttpMethod.Post, "/api/v1/cart/items")
        {
            Content = JsonContent.Create(new { variantId, quantity = 1 }),
        };
        add.Headers.Add("X-Requested-With", "JaadiPickles");
        var addResponse = await client.SendAsync(add);
        var guestCartCookie = addResponse.GuestCartCookieHeader();
        var cart = await addResponse.Content.ReadFromJsonAsync<JsonElement>();

        var products = await AdminHttpJsonExtensions.GetFromJsonAsync<JsonElement>(
            client,
            "/api/v1/admin/catalog/products",
            login.AccessToken);
        var productId = products[0].GetProperty("id").GetGuid();
        var adminDetail = await AdminHttpJsonExtensions.GetFromJsonAsync<JsonElement>(
            client,
            $"/api/v1/admin/catalog/products/{productId}",
            login.AccessToken);
        var variant = adminDetail.GetProperty("variants")[0];
        using var price = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/catalog/variants/{variantId}/price")
        {
            Content = JsonContent.Create(new
            {
                basePrice = variant.GetProperty("basePrice").GetDecimal(),
                sellingPrice = variant.GetProperty("sellingPrice").GetDecimal() + 5m,
                discountPrice = variant.GetProperty("discountPrice").ValueKind == JsonValueKind.Null
                    ? (decimal?)null
                    : variant.GetProperty("discountPrice").GetDecimal(),
                reason = "Cart test",
                rowVersion = variant.GetProperty("rowVersion").GetString(),
            }),
        };
        price.Headers.Add("X-Requested-With", "JaadiPickles");
        price.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(price)).StatusCode);

        using var getCart = new HttpRequestMessage(HttpMethod.Get, "/api/v1/cart");
        getCart.Headers.Add("X-Requested-With", "JaadiPickles");
        getCart.WithGuestCartCookie(guestCartCookie);
        var refreshed = await (await client.SendAsync(getCart)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(
            refreshed.GetProperty("issues").EnumerateArray(),
            i => i.GetProperty("code").GetString() == "cart.price_changed");

        using var ack = new HttpRequestMessage(HttpMethod.Post, "/api/v1/cart/acknowledge-prices")
        {
            Content = JsonContent.Create(new { rowVersion = refreshed.GetProperty("rowVersion").GetString() }),
        };
        ack.Headers.Add("X-Requested-With", "JaadiPickles");
        ack.WithGuestCartCookie(guestCartCookie);
        var acked = await (await client.SendAsync(ack)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.DoesNotContain(
            acked.GetProperty("lines").EnumerateArray(),
            l => l.GetProperty("priceChanged").GetBoolean());
    }

    [Fact]
    public async Task Inventory_outbox_is_written_when_stock_is_adjusted()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        var products = await AdminHttpJsonExtensions.GetFromJsonAsync<JsonElement>(
            client,
            "/api/v1/admin/catalog/products",
            login.AccessToken);
        var productId = products[0].GetProperty("id").GetGuid();
        var detail = await AdminHttpJsonExtensions.GetFromJsonAsync<JsonElement>(
            client,
            $"/api/v1/admin/catalog/products/{productId}",
            login.AccessToken);
        var variant = detail.GetProperty("variants")[0];
        var variantId = variant.GetProperty("id").GetGuid();

        using var adjust = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/catalog/variants/{variantId}/inventory")
        {
            Content = JsonContent.Create(new
            {
                quantityOnHand = 3,
                lowStockThreshold = 1,
                trackInventory = true,
                reason = "cart test",
                rowVersion = variant.GetProperty("inventory").GetProperty("rowVersion").GetString(),
            }),
        };
        adjust.Headers.Add("X-Requested-With", "JaadiPickles");
        adjust.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(adjust)).StatusCode);

        await _api.WithDbAsync(async db =>
        {
            Assert.True(await db.OutboxMessages.AnyAsync(m => m.Type == OutboxEventTypes.InventoryChanged));
        });
    }
}