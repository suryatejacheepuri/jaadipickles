using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Media;

public sealed record MediaUploadResult(string Url, string BlobName, string ContentType, long SizeBytes);

public interface IMediaBlobStorage
{
    Task<Result<MediaUploadResult>> UploadCatalogImageAsync(Stream content, string contentType, string fileName, CancellationToken cancellationToken);
}