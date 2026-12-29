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
        var client = new BlobContainerClient(settings.AzureBlobConnectionString, settings.ContainerName);
        await client.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: cancellationToken);
        var blob = client.GetBlobClient(blobName);

        await blob.UploadAsync(
            content,
            new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
            },
            cancellationToken);

        var url = BuildPublicUrl(settings, blobName);
        LogUploaded(logger, blobName, url);
        return new MediaUploadResult(url, blobName, contentType, content.Length);
    }

    private static string BuildPublicUrl(MediaOptions settings, string blobName)
    {
        if (!string.IsNullOrWhiteSpace(settings.PublicBaseUrl))
        {
            return $"{settings.PublicBaseUrl.TrimEnd('/')}/{blobName}";
        }

        if (TryParseAccountBlobBase(settings.AzureBlobConnectionString!, settings.ContainerName, out var baseUrl))
        {
            return $"{baseUrl}/{blobName}";
        }

        throw new InvalidOperationException("Media: configure PublicBaseUrl or a valid AzureBlobConnectionString.");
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
}