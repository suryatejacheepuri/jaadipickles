using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Media;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.Media;

internal sealed partial class AzureBlobMediaStorage(
    IOptions<MediaOptions> options,
    ILogger<AzureBlobMediaStorage> logger) : IMediaBlobStorage
{
    public async Task<Result<MediaUploadResult>> UploadCatalogImageAsync(
        Stream content,
        string contentType,
        string fileName,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.AzureBlobConnectionString))
        {
            return new Error("media_not_configured", "Azure Blob Storage is not configured.", ErrorType.Validation);
        }

        if (!settings.AllowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            return new Error("media_type_not_allowed", "Only JPEG, PNG, and WebP images are allowed.", ErrorType.Validation);
        }

        var safeName = SanitizeFileName(fileName);
        var prefix = string.IsNullOrWhiteSpace(settings.ContentRootPath)
            ? "catalog"
            : $"{settings.ContentRootPath.Trim('/')}/catalog";
        var blobName = $"{prefix}/{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}-{safeName}";

        try
        {
            var client = new BlobContainerClient(settings.AzureBlobConnectionString, settings.ContainerName);
            // Do not request blob-level public access here — many storage accounts forbid it and throw 403.
            await client.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
            var blob = client.GetBlobClient(blobName);

            await blob.UploadAsync(
                content,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
                },
                cancellationToken);

            if (!TryBuildPublicUrl(settings, blobName, out var url))
            {
                return new Error(
                    "media_url_not_configured",
                    "Set Media__PublicBaseUrl (recommended) or use a standard Azure Storage connection string with AccountName.",
                    ErrorType.Validation);
            }

            LogUploaded(logger, blobName, url);
            return new MediaUploadResult(url, blobName, contentType, content.Length);
        }
        catch (RequestFailedException ex)
        {
            LogUploadFailed(logger, ex, settings.ContainerName, blobName);
            return new Error(
                "media_upload_failed",
                "Could not save the image to blob storage. Verify the storage connection string, container name, and that the API identity can write blobs.",
                ErrorType.Validation);
        }
    }

    private static bool TryBuildPublicUrl(MediaOptions settings, string blobName, out string url)
    {
        url = string.Empty;
        if (!string.IsNullOrWhiteSpace(settings.PublicBaseUrl))
        {
            url = $"{settings.PublicBaseUrl.TrimEnd('/')}/{blobName}";
            return true;
        }

        if (TryParseAccountBlobBase(settings.AzureBlobConnectionString!, settings.ContainerName, out var baseUrl))
        {
            url = $"{baseUrl}/{blobName}";
            return true;
        }

        return false;
    }

    private static bool TryParseAccountBlobBase(string connectionString, string containerName, out string baseUrl)
    {
        baseUrl = string.Empty;
        var prefixes = new MediaOptions { AzureBlobConnectionString = connectionString, ContainerName = containerName }.AllowedPublicUrlPrefixes();
        if (prefixes.Count == 0)
        {
            return false;
        }

        baseUrl = prefixes[0];
        return true;
    }

    private static string SanitizeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName.Trim());
        if (string.IsNullOrWhiteSpace(name))
        {
            return "image.jpg";
        }

        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '-');
        }

        return name.Length > 120 ? name[..120] : name;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Uploaded catalog media to {BlobName} ({Url})")]
    private static partial void LogUploaded(ILogger logger, string blobName, string url);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Blob upload failed for {BlobName} in container {ContainerName}")]
    private static partial void LogUploadFailed(ILogger logger, Exception exception, string containerName, string blobName);
}