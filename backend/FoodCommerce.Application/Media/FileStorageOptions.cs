namespace FoodCommerce.Application.Media;

/// <summary>
/// Azure App Service style settings (<c>FileStorage__*</c> environment variables).
/// When present, these override the corresponding <see cref="MediaOptions"/> values.
/// </summary>
public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    public string? AzureConnectionString { get; set; }

    public string? AzureContainer { get; set; }

    /// <summary>Blob path prefix inside the container (e.g. <c>Content</c>).</summary>
    public string? ContentRootPath { get; set; }

    public long? MaxFileSizeBytes { get; set; }

    /// <summary>Public CDN or blob base URL returned after upload (maps to <see cref="MediaOptions.PublicBaseUrl"/>).</summary>
    public string? PublicBaseUrl { get; set; }
}