using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Media;

public sealed record CatalogBlobOpenResult(Stream Content, string ContentType, string? ETag);

public interface ICatalogBlobReader
{
    Task<Result<CatalogBlobOpenResult>> OpenCatalogBlobAsync(string blobName, CancellationToken cancellationToken);
}