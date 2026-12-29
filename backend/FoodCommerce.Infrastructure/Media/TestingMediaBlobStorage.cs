using FoodCommerce.Application.Common;
using FoodCommerce.Application.Media;

namespace FoodCommerce.Infrastructure.Media;

/// <summary>Integration-test stand-in; returns deterministic HTTPS URLs without touching Azure.</summary>
internal sealed class TestingMediaBlobStorage : IMediaBlobStorage
{
    public Task<Result<MediaUploadResult>> UploadCatalogImageAsync(
        Stream content,
        string contentType,
        string fileName,
        CancellationToken cancellationToken)
    {
        var blobName = $"catalog/test/{Guid.NewGuid():N}-{Path.GetFileName(fileName)}";
        var url = $"https://test-storage.example/catalog-media/{blobName}";
        return Task.FromResult<Result<MediaUploadResult>>(new MediaUploadResult(url, blobName, contentType, content.Length));
    }
}