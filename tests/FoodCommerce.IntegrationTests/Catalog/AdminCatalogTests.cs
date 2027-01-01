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
        ["BootstrapAdmin:Email"] = "admin.catalog@test.com",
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
    public async Task Unpublished_slug_returns_not_found()
    {
        var client = _api.CreateApiClient();
        var response = await client.GetAsync("/api/v1/storefront/products/does-not-exist-jaadi");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_returns_for_bootstrap_admin()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        Assert.Equal(HttpStatusCode.OK, login.Response.StatusCode);
        var response = await client.GetWithTokenAsync("/api/v1/admin/catalog/dashboard", login.AccessToken);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
    }

    [Fact]
    public async Task Dashboard_accepts_from_and_to_query_params()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        var response = await client.GetWithTokenAsync(
            "/api/v1/admin/catalog/dashboard?from=2026-01-01&to=2026-01-31",
            login.AccessToken);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("periodFrom", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Price_change_persists_history_audit_and_outbox()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        Assert.Equal(HttpStatusCode.OK, login.Response.StatusCode);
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
    public async Task Category_create_returns_active_category()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        Assert.Equal(HttpStatusCode.OK, login.Response.StatusCode);
        var unique = Guid.NewGuid().ToString("N")[..8];
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/catalog/categories")
        {
            Content = JsonContent.Create(new
            {
                name = $"Test pickles {unique}",
                slug = $"test-pickles-{unique}",
                description = (string?)null,
                parentCategoryId = (Guid?)null,
                displayOrder = 99,
                isActive = true,
                isVisible = true,
                showInNavigation = false,
                imageUrl = (string?)null,
                bannerImageUrl = (string?)null,
                seoTitle = (string?)null,
                seoDescription = (string?)null,
                seoKeywords = (string?)null,
            }),
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"test-pickles-{unique}", body.GetProperty("slug").GetString());
    }

    [Fact]
    public async Task Product_publish_and_unpublish_controls_storefront_visibility()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        var categories = await client.GetFromJsonAsync<List<AdminCategoryJson>>("/api/v1/admin/catalog/categories", login.AccessToken);
        var categoryId = categories![0].Id;
        var unique = Guid.NewGuid().ToString("N")[..10];
        var slug = $"draft-pickle-{unique}";
        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/catalog/products")
        {
            Content = JsonContent.Create(new
            {
                name = $"Draft pickle {unique}",
                slug,
                shortDescription = "Lifecycle test",
                description = (string?)null,
                categoryId,
                subcategoryId = (Guid?)null,
                taxClassId = (Guid?)null,
                status = 1,
                isFeatured = false,
                isBestseller = false,
                isNewArrival = false,
                seoTitle = (string?)null,
                seoDescription = (string?)null,
                seoKeywords = (string?)null,
                rowVersion = (byte[]?)null,
                variants = new[]
                {
                    new
                    {
                        id = (Guid?)null,
                        sku = $"JP-TEST-{unique}".ToUpperInvariant(),
                        name = "Jar",
                        packageSize = (string?)null,
                        netWeightGrams = (int?)500,
                        basePrice = 199m,
                        sellingPrice = 179m,
                        discountPrice = (decimal?)null,
                        isDefault = true,
                        isActive = true,
                        displayOrder = 0,
                        rowVersion = (byte[]?)null,
                        inventory = (object?)null,
                    },
                },
                images = Array.Empty<object>(),
                attributes = Array.Empty<object>(),
            }),
        };
        createRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var create = await client.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<AdminProductDetailJson>();
        Assert.NotNull(created);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/storefront/products/{slug}")).StatusCode);

        var publishBody = await BuildProductUpsertAsync(client, login.AccessToken!, created!.Id, status: 2);
        using var publishRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/catalog/products/{created!.Id}")
        {
            Content = JsonContent.Create(publishBody),
        };
        publishRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var publish = await client.SendAsync(publishRequest);
        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/storefront/products/{slug}")).StatusCode);

        var unpublishBody = await BuildProductUpsertAsync(client, login.AccessToken!, created!.Id, status: 3);
        using var unpublishRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/catalog/products/{created.Id}")
        {
            Content = JsonContent.Create(unpublishBody),
        };
        unpublishRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var unpublish = await client.SendAsync(unpublishRequest);
        Assert.Equal(HttpStatusCode.OK, unpublish.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/storefront/products/{slug}")).StatusCode);
    }

    [Fact]
    public async Task Product_archive_lists_as_archived_in_admin()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        var categories = await client.GetFromJsonAsync<List<AdminCategoryJson>>("/api/v1/admin/catalog/categories", login.AccessToken);
        var unique = Guid.NewGuid().ToString("N")[..10];
        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/catalog/products")
        {
            Content = JsonContent.Create(new
            {
                name = $"Archive me {unique}",
                slug = $"archive-me-{unique}",
                shortDescription = (string?)null,
                description = (string?)null,
                categoryId = categories![0].Id,
                subcategoryId = (Guid?)null,
                taxClassId = (Guid?)null,
                status = 1,
                isFeatured = false,
                isBestseller = false,
                isNewArrival = false,
                seoTitle = (string?)null,
                seoDescription = (string?)null,
                seoKeywords = (string?)null,
                rowVersion = (byte[]?)null,
                variants = new[]
                {
                    new
                    {
                        sku = $"JP-ARC-{unique}".ToUpperInvariant(),
                        name = "Jar",
                        basePrice = 99m,
                        sellingPrice = 99m,
                        discountPrice = (decimal?)null,
                        isDefault = true,
                        isActive = true,
                        displayOrder = 0,
                    },
                },
                images = Array.Empty<object>(),
                attributes = Array.Empty<object>(),
            }),
        };
        createRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var create = await client.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<AdminProductDetailJson>();
        var productId = created!.Id;
        using var archiveRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/catalog/products/{productId}/archive");
        archiveRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var archive = await client.SendAsync(archiveRequest);
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
        var list = await client.GetFromJsonAsync<List<AdminProductJson>>("/api/v1/admin/catalog/products", login.AccessToken);
        var row = Assert.Single(list!, p => p.Id == productId);
        Assert.Equal("Archived", row.Status);
    }

    [Fact]
    public async Task Inventory_adjust_persists_and_requires_row_version_when_present()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        var products = await client.GetFromJsonAsync<List<AdminProductJson>>(
            "/api/v1/admin/catalog/products",
            login.AccessToken);
        var product = products!.First(p => p.Slug == "avakaya-mango-pickle");
        var detail = await client.GetFromJsonAsync<AdminProductDetailJson>(
            $"/api/v1/admin/catalog/products/{product.Id}",
            login.AccessToken);
        var variant = detail!.Variants.First(v => v.Sku == "JP-AVAKAYA-500");
        var inv = variant.Inventory!;
        var newQty = inv.QuantityOnHand + 3;

        using var updateRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/catalog/variants/{variant.Id}/inventory")
        {
            Content = JsonContent.Create(new
            {
                quantityOnHand = newQty,
                lowStockThreshold = inv.LowStockThreshold,
                trackInventory = inv.TrackInventory,
                reason = "Integration inventory",
                rowVersion = inv.RowVersion,
            }),
        };
        updateRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var update = await client.SendAsync(updateRequest);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        using var missingVersionRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/catalog/variants/{variant.Id}/inventory")
        {
            Content = JsonContent.Create(new
            {
                quantityOnHand = newQty,
                lowStockThreshold = inv.LowStockThreshold,
                trackInventory = inv.TrackInventory,
                reason = "Missing version",
                rowVersion = (string?)null,
            }),
        };
        missingVersionRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken!);
        var bad = await client.SendAsync(missingVersionRequest);
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task Invalid_price_relationship_is_rejected()
    {
        var client = _api.CreateApiClient();
        var login = await client.LoginAsync("admin.catalog@test.com", "Admin&Pickle2026");
        Assert.Equal(HttpStatusCode.OK, login.Response.StatusCode);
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

    private static async Task<object> BuildProductUpsertAsync(HttpClient client, string token, Guid productId, int status)
    {
        var fresh = await client.GetFromJsonAsync<AdminProductDetailFullJson>($"/api/v1/admin/catalog/products/{productId}", token);
        return new
        {
            name = fresh!.Name,
            slug = fresh.Slug,
            shortDescription = fresh.ShortDescription,
            description = fresh.Description,
            categoryId = fresh.CategoryId,
            subcategoryId = fresh.SubcategoryId,
            taxClassId = fresh.TaxClassId,
            status,
            isFeatured = fresh.IsFeatured,
            isBestseller = fresh.IsBestseller,
            isNewArrival = fresh.IsNewArrival,
            seoTitle = fresh.SeoTitle,
            seoDescription = fresh.SeoDescription,
            seoKeywords = fresh.SeoKeywords,
            rowVersion = fresh.RowVersion,
            variants = fresh.Variants.Select(v => new
            {
                id = v.Id,
                sku = v.Sku,
                name = v.Name,
                packageSize = v.PackageSize,
                netWeightGrams = v.NetWeightGrams,
                basePrice = v.BasePrice,
                sellingPrice = v.SellingPrice,
                discountPrice = v.DiscountPrice,
                isDefault = v.IsDefault,
                isActive = v.IsActive,
                displayOrder = v.DisplayOrder,
                rowVersion = v.RowVersion,
                inventory = v.Inventory is null
                    ? null
                    : new
                    {
                        quantityOnHand = v.Inventory.QuantityOnHand,
                        quantityReserved = v.Inventory.QuantityReserved,
                        lowStockThreshold = v.Inventory.LowStockThreshold,
                        trackInventory = v.Inventory.TrackInventory,
                        rowVersion = v.Inventory.RowVersion,
                    },
            }),
            images = fresh.Images,
            attributes = fresh.Attributes,
        };
    }

    private sealed record AdminCategoryJson(Guid Id, string Slug);

    private sealed record AdminProductJson(Guid Id, string Slug, string Status);

    private sealed record AdminProductDetailJson(Guid Id, IReadOnlyList<AdminVariantJson> Variants);

    private sealed record AdminProductDetailFullJson(
        Guid Id,
        string Name,
        string Slug,
        string? ShortDescription,
        string? Description,
        Guid CategoryId,
        Guid? SubcategoryId,
        Guid? TaxClassId,
        bool IsFeatured,
        bool IsBestseller,
        bool IsNewArrival,
        string? SeoTitle,
        string? SeoDescription,
        string? SeoKeywords,
        string RowVersion,
        IReadOnlyList<AdminVariantJson> Variants,
        IReadOnlyList<object> Images,
        IReadOnlyList<object> Attributes);

    private sealed record AdminVariantJson(
        Guid Id,
        string Sku,
        string Name,
        string? PackageSize,
        int? NetWeightGrams,
        decimal BasePrice,
        decimal SellingPrice,
        decimal? DiscountPrice,
        bool IsDefault,
        bool IsActive,
        int DisplayOrder,
        int PriceVersion,
        string RowVersion,
        AdminInventoryJson? Inventory);

    private sealed record AdminInventoryJson(int QuantityOnHand, int QuantityReserved, int LowStockThreshold, bool TrackInventory, string RowVersion);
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