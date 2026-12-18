using System.Net;
using System.Net.Http.Json;
using FoodCommerce.IntegrationTests.Infrastructure;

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
            "/api/v1/storefront/products?minPrice=400&maxPrice=500&pageSize=50");

        Assert.NotNull(page);
        Assert.NotEmpty(page!.Items);
        Assert.All(page.Items, p => Assert.InRange(p.Price, 400, 500));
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

    private sealed record NavigationCategoryJson(Guid Id, string Name, string Slug, List<NavigationCategoryJson>? Children);

    private sealed record ProductListJson(List<ProductCardJson> Items, string? NextCursor, int PageSize);

    private sealed record ProductCardJson(
        Guid Id,
        string Name,
        string Slug,
        string CategorySlug,
        decimal Price);
}