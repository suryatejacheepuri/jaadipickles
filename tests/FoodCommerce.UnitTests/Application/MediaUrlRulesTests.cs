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
        ContentRootPath = "Content",
    };

    [Fact]
    public void Allows_blob_prefix_urls() =>
        Assert.True(MediaUrlRules.IsAllowedCatalogMediaUrl("https://jaadi.blob.core.windows.net/catalog-media/catalog/x.jpg", Options(), required: true));

    [Fact]
    public void Allows_legacy_static_paths() =>
        Assert.True(MediaUrlRules.IsAllowedCatalogMediaUrl("/images/catalog/products/a.jpg", Options(), required: true));

    [Fact]
    public void Allows_storefront_catalog_media_proxy_urls() =>
        Assert.True(
            MediaUrlRules.IsAllowedCatalogMediaUrl(
                "https://jaadipickles.example.centralindia.azurewebsites.net/api/v1/storefront/catalog-media/Content/catalog/2026/12/photo.jpg",
                Options(),
                required: true));

    [Fact]
    public void Allows_bare_content_catalog_blob_keys() =>
        Assert.True(
            MediaUrlRules.IsAllowedCatalogMediaUrl(
                "Content/catalog/2026/12/0c14255b55ef4a289562c09ec6c78def-1000328855.jpg",
                Options(),
                required: true));

    [Fact]
    public void Blocks_unlisted_hosts() =>
        Assert.False(MediaUrlRules.IsAllowedCatalogMediaUrl("https://evil.example.com/a.jpg", Options(), required: true));

    [Fact]
    public void TryGetCatalogBlobName_normalizes_catalog_prefix_when_content_root_configured()
    {
        Assert.True(
            MediaUrlRules.TryGetCatalogBlobName("catalog/2026/12/a.jpg", Options(), out var blobName));
        Assert.Equal("Content/catalog/2026/12/a.jpg", blobName);
    }
}