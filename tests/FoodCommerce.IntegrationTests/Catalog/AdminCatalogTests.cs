using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Domain.Platform;
using FoodCommerce.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.IntegrationTests.Catalog;

[Collection(DatabaseCollection.Name)]
public sealed class AdminCatalogTests(SqlServerFixture database)
{
    private readonly ApiFactory _api = database.GetApi("admin-catalog", new Dictionary<string, string?>
    {
        ["Database:SeedCatalogOnStartup"] = "true",
        ["BootstrapAdmin:Email"] = "admin.catalog@example.com",
        ["BootstrapAdmin:Password"] = "Admin&Pickle2026",
        ["BootstrapAdmin:MobileNumber"] = "+919222222222",
    });

    [Fact]
    public async Task Product_detail_returns_variants_and_attributes()
    {
        var client = _api.CreateApiClient();
        var detail = await client.GetFromJsonAsync<JsonElement>("/api/v1/storefront/products/avakaya-mango-pickle");
        Assert.True(detail.GetProperty("variants").GetArrayLength() >= 3);
        Assert.True(detail.GetProperty("attributes").GetArrayLength() >= 3);
    }

    [Fact]
    public async Task Dashboard_returns_for_bootstrap_admin()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@example.com", "Admin&Pickle2026");
        Assert.Equal(HttpStatusCode.OK, login.Response.StatusCode);
        var response = await client.GetWithTokenAsync("/api/v1/admin/catalog/dashboard", login.AccessToken);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
    }

    [Fact]
    public async Task Unpublished_slug_returns_not_found()
    {
        var client = _api.CreateApiClient();
        var response = await client.GetAsync("/api/v1/storefront/products/does-not-exist-jaadi");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Price_change_persists_history_audit_and_outbox()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@example.com", "Admin&Pickle2026");
        Assert.Equal(HttpStatusCode.OK, login.Response.StatusCode);
        Assert.NotNull(login.AccessToken);
        var products = await client.GetFromJsonAsync<List<AdminProductJson>>(
            "/api/v1/admin/catalog/products",
            login.AccessToken);
        Assert.NotNull(products);
        var product = products!.First(p => p.Slug == "avakaya-mango-pickle");
        var detail = await client.GetFromJsonAsync<AdminProductDetailJson>(
            $"/api/v1/admin/catalog/products/{product.Id}",
            login.AccessToken);
        var variant = detail!.Variants.First(v => v.Sku == "JP-AVAKAYA-500");

        using var updateRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/catalog/variants/{variant.Id}/price")
        {
            Content = JsonContent.Create(new
            {
                basePrice = variant.BasePrice,
                sellingPrice = variant.SellingPrice + 10m,
                discountPrice = variant.DiscountPrice,
                reason = "Integration test",
                rowVersion = variant.RowVersion,
            }),
        };
        updateRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var update = await client.SendAsync(updateRequest);

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var body = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("priceVersion").GetInt32() > variant.PriceVersion);

        await _api.WithDbAsync(async db =>
        {
            var history = await db.PriceHistory.Where(h => h.VariantId == variant.Id).OrderByDescending(h => h.ChangedAtUtc).FirstAsync();
            Assert.Equal(variant.SellingPrice + 10, history.NewSellingPrice);
            var audits = await db.AuditLogs.Where(a => a.Action == AuditActions.VariantPriceChanged && a.EntityId == variant.Id.ToString()).ToListAsync();
            Assert.NotEmpty(audits);
            Assert.All(audits, a => Assert.NotNull(a.UserId));
            Assert.True(await db.OutboxMessages.AnyAsync(m => m.Type == OutboxEventTypes.PriceChanged));
        });
    }

    [Fact]
    public async Task Invalid_price_relationship_is_rejected()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@example.com", "Admin&Pickle2026");
        Assert.Equal(HttpStatusCode.OK, login.Response.StatusCode);
        Assert.NotNull(login.AccessToken);
        var detail = await client.GetFromJsonAsync<AdminProductDetailJson>(
            "/api/v1/admin/catalog/products/" + (await FirstProductId(client, login.AccessToken)),
            login.AccessToken);
        var variant = detail!.Variants[0];
        using var badRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/catalog/variants/{variant.Id}/price")
        {
            Content = JsonContent.Create(new { basePrice = 50m, sellingPrice = 80m, discountPrice = (decimal?)null, rowVersion = variant.RowVersion }),
        };
        badRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var response = await client.SendAsync(badRequest);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<Guid> FirstProductId(HttpClient client, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/catalog/products");
        if (token is not null)
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        var list = await client.SendAsync(request);
        list.EnsureSuccessStatusCode();
        var products = await list.Content.ReadFromJsonAsync<List<AdminProductJson>>();
        return products![0].Id;
    }

    private sealed record AdminProductJson(Guid Id, string Slug);

    private sealed record AdminProductDetailJson(IReadOnlyList<AdminVariantJson> Variants);

    private sealed record AdminVariantJson(Guid Id, string Sku, decimal BasePrice, decimal SellingPrice, decimal? DiscountPrice, int PriceVersion, string RowVersion);
}

internal static class AdminHttpJsonExtensions
{
    public static async Task<T?> GetFromJsonAsync<T>(this HttpClient client, string url, string? accessToken, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (accessToken is not null)
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        }

        var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
    }
}