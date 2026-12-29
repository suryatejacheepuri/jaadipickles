using FoodCommerce.Application.Media;
using FoodCommerce.Application.Security;
using Xunit;

namespace FoodCommerce.UnitTests.Application;

public sealed class MediaUrlRulesTests
{
    private static MediaOptions Options() => new()
    {
        AzureBlobConnectionString = "DefaultEndpointsProtocol=https;AccountName=jaadi;AccountKey=x==;EndpointSuffix=core.windows.net",
        ContainerName = "catalog-media",
        PublicBaseUrl = "https://jaadi.blob.core.windows.net/catalog-media",
    };

    [Fact]
    public void Allows_blob_prefix_urls() =>
        Assert.True(MediaUrlRules.IsAllowedCatalogMediaUrl("https://jaadi.blob.core.windows.net/catalog-media/catalog/x.jpg", Options(), required: true));

    [Fact]
    public void Allows_legacy_static_paths() =>
        Assert.True(MediaUrlRules.IsAllowedCatalogMediaUrl("/images/catalog/products/a.jpg", Options(), required: true));

    [Fact]
    public void Blocks_unlisted_hosts() =>
        Assert.False(MediaUrlRules.IsAllowedCatalogMediaUrl("https://evil.example.com/a.jpg", Options(), required: true));
}