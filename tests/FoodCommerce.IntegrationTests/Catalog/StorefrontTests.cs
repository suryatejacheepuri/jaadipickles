using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FoodCommerce.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.IntegrationTests.Catalog;

[Collection(DatabaseCollection.Name)]
public sealed class StorefrontTests(SqlServerFixture database)
{
    private readonly ApiFactory _api = database.GetApi("catalog", new Dictionary<string, string?>
    {
        ["Database:SeedCatalogOnStartup"] = "true",
    });

    [Fact]
    public async Task Navigation_returns_visible_categories_without_authentication()
    {
        var client = _api.CreateApiClient();
        var response = await client.GetAsync("/api/v1/storefront/navigation");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<NavigationCategoryJson>>();
        Assert.NotNull(items);
        Assert.True(items.Count >= 5);
        Assert.Contains(items, c => c.Slug == "pickles" && c.Children?.Count > 0);
    }

    [Fact]
    public async Task Product_search_finds_by_name_and_category()
    {
        var client = _api.CreateApiClient();

        var byName = await client.GetFromJsonAsync<ProductListJson>("/api/v1/storefront/products?q=mango&pageSize=10");
        Assert.NotNull(byName);
        Assert.Contains(byName!.Items, p => p.Name.Contains("Mango", StringComparison.OrdinalIgnoreCase));

        var byCategory = await client.GetFromJsonAsync<ProductListJson>(
            "/api/v1/storefront/products?categorySlug=mango-pickles&pageSize=10");
        Assert.NotNull(byCategory);
        Assert.NotEmpty(byCategory!.Items);
        Assert.All(byCategory.Items, p => Assert.Equal("mango-pickles", p.CategorySlug));
    }

    [Fact]
    public async Task Price_filter_excludes_out_of_range_products()
    {
        var client = _api.CreateApiClient();
        var page = await client.GetFromJsonAsync<ProductListJson>(
            "/api/v1/storefront/products?minPrice=300&maxPrice=360&pageSize=48");

        Assert.NotNull(page);
        Assert.NotEmpty(page!.Items);
        Assert.All(page.Items, p => Assert.InRange(p.Price, 300, 360));
    }

    [Fact]
    public async Task Empty_catalog_returns_empty_navigation_and_product_list()
    {
        var client = database.GetApi("catalog-empty", new Dictionary<string, string?> { ["Database:SeedCatalogOnStartup"] = "false" })
            .CreateApiClient();
        var nav = await client.GetFromJsonAsync<List<NavigationCategoryJson>>("/api/v1/storefront/navigation");
        Assert.NotNull(nav);
        Assert.Empty(nav!);

        var products = await client.GetFromJsonAsync<ProductListJson>("/api/v1/storefront/products");
        Assert.NotNull(products);
        Assert.Empty(products!.Items);
        Assert.Null(products.NextCursor);
    }

    [Fact]
    public async Task Search_with_no_matches_returns_empty_page()
    {
        var client = _api.CreateApiClient();
        var page = await client.GetFromJsonAsync<ProductListJson>("/api/v1/storefront/products?q=zzzz-no-match-jaadi&pageSize=10");
        Assert.NotNull(page);
        Assert.Empty(page!.Items);
    }

    [Fact]
    public async Task Invalid_price_range_returns_validation_problem()
    {
        var client = _api.CreateApiClient();
        var response = await client.GetAsync("/api/v1/storefront/products?minPrice=500&maxPrice=100");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_cursor_returns_validation_problem()
    {
        var client = _api.CreateApiClient();
        var response = await client.GetAsync("/api/v1/storefront/products?cursor=not-a-cursor");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task In_stock_only_excludes_zero_inventory_products()
    {
        var client = _api.CreateApiClient();
        var all = await client.GetFromJsonAsync<ProductListJson>("/api/v1/storefront/products?q=Ribbon%20Pakoda&pageSize=5");
        Assert.NotNull(all);
        Assert.Contains(all!.Items, p => p.Slug == "ribbon-pakoda");

        var inStock = await client.GetFromJsonAsync<ProductListJson>(
            "/api/v1/storefront/products?q=Ribbon%20Pakoda&inStockOnly=true&pageSize=5");
        Assert.NotNull(inStock);
        Assert.DoesNotContain(inStock!.Items, p => p.Slug == "ribbon-pakoda");
    }

    [Fact]
    public async Task Product_detail_includes_multiple_variants()
    {
        var client = _api.CreateApiClient();
        var response = await client.GetAsync("/api/v1/storefront/products/avakaya-mango-pickle");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("variants").GetArrayLength() >= 3);
        Assert.True(json.GetProperty("attributes").GetArrayLength() >= 1);
    }

    [Fact]
    public async Task Sitemap_lists_static_routes_and_catalogue_slugs()
    {
        var client = _api.CreateApiClient();
        var entries = await client.GetFromJsonAsync<List<SitemapEntryJson>>("/api/v1/storefront/sitemap");
        Assert.NotNull(entries);
        Assert.Contains(entries!, e => e.Path == "/");
        Assert.Contains(entries!, e => e.Path == "/shop");
        Assert.Contains(entries!, e => e.Path.StartsWith("/categories/pickles", StringComparison.Ordinal));
        Assert.Contains(entries!, e => e.Path == "/products/avakaya-mango-pickle");
    }

    [Fact]
    public async Task Contact_form_persists_message()
    {
        var client = _api.CreateApiClient();
        var body = new
        {
            name = "Asha Rao",
            email = "asha.contact@example.com",
            message = "I would like to know about bulk orders for festival gifting.",
        };

        var response = await client.PostAsJsonAsync("/api/v1/storefront/contact", body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ContactResponseJson>();
        Assert.NotNull(payload);
        Assert.True(payload!.Received);
        Assert.NotEqual(Guid.Empty, payload.Id);

        await _api.WithDbAsync(async db =>
        {
            var stored = await db.ContactMessages.AsNoTracking().SingleAsync(m => m.Id == payload.Id);
            Assert.Equal(body.name, stored.Name);
            Assert.Equal(body.email, stored.Email);
            Assert.Equal(body.message, stored.Message);
        });
    }

    [Fact]
    public async Task Contact_form_rejects_short_message()
    {
        var client = _api.CreateApiClient();
        var response = await client.PostAsJsonAsync(
            "/api/v1/storefront/contact",
            new { name = "Test", email = "test@example.com", message = "short" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Pagination_returns_next_cursor()
    {
        var client = _api.CreateApiClient();
        var first = await client.GetFromJsonAsync<ProductListJson>("/api/v1/storefront/products?pageSize=5");
        Assert.NotNull(first);
        Assert.Equal(5, first!.Items.Count);
        Assert.False(string.IsNullOrEmpty(first.NextCursor));

        var second = await client.GetFromJsonAsync<ProductListJson>(
            $"/api/v1/storefront/products?pageSize=5&cursor={Uri.EscapeDataString(first.NextCursor!)}");
        Assert.NotNull(second);
        Assert.NotEmpty(second!.Items);
        Assert.True(second.Items[0].Id != first.Items[0].Id);
    }

    private sealed record SitemapEntryJson(string Path, DateTimeOffset? LastModifiedUtc);

    private sealed record NavigationCategoryJson(Guid Id, string Name, string Slug, List<NavigationCategoryJson>? Children);

    private sealed record ProductListJson(List<ProductCardJson> Items, string? NextCursor, int PageSize);

    private sealed record ProductCardJson(
        Guid Id,
        string Name,
        string Slug,
        string CategorySlug,
        decimal Price,
        bool InStock);

    private sealed record ContactResponseJson(Guid Id, bool Received);
}