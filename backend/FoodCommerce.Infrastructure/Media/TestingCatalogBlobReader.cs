using FoodCommerce.Application.Common;
using FoodCommerce.Application.Media;

namespace FoodCommerce.Infrastructure.Media;

internal sealed class TestingCatalogBlobReader : ICatalogBlobReader
{
    public Task<Result<CatalogBlobOpenResult>> OpenCatalogBlobAsync(string blobName, CancellationToken cancellationToken) =>
        Task.FromResult<Result<CatalogBlobOpenResult>>(
            new Error("media_not_found", "Image not found.", ErrorType.NotFound));
}