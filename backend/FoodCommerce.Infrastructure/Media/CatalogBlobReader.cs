using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Media;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.Media;

internal sealed class CatalogBlobReader(IOptions<MediaOptions> options) : ICatalogBlobReader
{
    public async Task<Result<CatalogBlobOpenResult>> OpenCatalogBlobAsync(string blobName, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.AzureBlobConnectionString))
        {
            return new Error("media_not_configured", "Azure Blob Storage is not configured.", ErrorType.Validation);
        }

        if (!CatalogBlobPathRules.IsSafeCatalogBlobPath(blobName, settings))
        {
            return new Error("media_not_found", "Image not found.", ErrorType.NotFound);
        }

        var storageKey = CatalogBlobPathRules.NormalizeCatalogBlobName(blobName, settings);

        try
        {
            var client = new BlobContainerClient(settings.AzureBlobConnectionString, settings.ContainerName);
            var blob = client.GetBlobClient(storageKey);
            if (!await blob.ExistsAsync(cancellationToken))
            {
                return new Error("media_not_found", "Image not found.", ErrorType.NotFound);
            }

            var download = await blob.DownloadStreamingAsync(cancellationToken: cancellationToken);
            var contentType = download.Value.Details.ContentType;
            if (string.IsNullOrWhiteSpace(contentType))
            {
                contentType = "application/octet-stream";
            }

            return new CatalogBlobOpenResult(download.Value.Content, contentType, download.Value.Details.ETag.ToString());
        }
        catch (RequestFailedException)
        {
            return new Error("media_not_found", "Image not found.", ErrorType.NotFound);
        }
    }

}