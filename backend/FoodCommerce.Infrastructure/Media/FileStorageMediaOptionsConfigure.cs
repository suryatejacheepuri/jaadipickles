using FoodCommerce.Application.Media;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.Media;

internal sealed class FileStorageMediaOptionsConfigure(IConfiguration configuration) : IConfigureOptions<MediaOptions>
{
    public void Configure(MediaOptions options)
    {
        var fileStorage = configuration.GetSection(FileStorageOptions.SectionName);
        if (!fileStorage.Exists())
        {
            return;
        }

        var connectionString = fileStorage[nameof(FileStorageOptions.AzureConnectionString)];
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            options.AzureBlobConnectionString = connectionString;
        }

        var container = fileStorage[nameof(FileStorageOptions.AzureContainer)];
        if (!string.IsNullOrWhiteSpace(container))
        {
            options.ContainerName = container;
        }

        var contentRoot = fileStorage[nameof(FileStorageOptions.ContentRootPath)];
        if (!string.IsNullOrWhiteSpace(contentRoot))
        {
            options.ContentRootPath = contentRoot.Trim().Trim('/');
        }

        var maxBytes = fileStorage[nameof(FileStorageOptions.MaxFileSizeBytes)];
        if (long.TryParse(maxBytes, out var parsed) && parsed > 0)
        {
            options.MaxUploadBytes = parsed;
        }

        var publicBase = fileStorage[nameof(FileStorageOptions.PublicBaseUrl)];
        if (!string.IsNullOrWhiteSpace(publicBase))
        {
            options.PublicBaseUrl = publicBase.TrimEnd('/');
        }
    }
}