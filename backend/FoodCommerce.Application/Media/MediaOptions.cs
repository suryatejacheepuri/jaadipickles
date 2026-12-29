namespace FoodCommerce.Application.Media;

public sealed class MediaOptions
{
    public const string SectionName = "Media";

    /// <summary>Azure Storage connection string (use Azurite locally). Required outside Testing.</summary>
    public string? AzureBlobConnectionString { get; set; }

    public string ContainerName { get; set; } = "catalog-media";

    /// <summary>Optional folder prefix inside the container (see <see cref="FileStorageOptions.ContentRootPath"/>).</summary>
    public string ContentRootPath { get; set; } = string.Empty;

    /// <summary>Optional CDN or custom host prefix for public URLs (must match uploaded blob paths).</summary>
    public string? PublicBaseUrl { get; set; }

    public long MaxUploadBytes { get; set; } = 5_242_880;

    public string[] AllowedContentTypes { get; set; } =
    [
        "image/jpeg",
        "image/png",
        "image/webp",
    ];

    /// <summary>Legacy storefront static paths and seeded dev assets.</summary>
    public string[] AllowedRelativePathPrefixes { get; set; } = ["/images/"];

    public IReadOnlyList<string> AllowedPublicUrlPrefixes()
    {
        var prefixes = new List<string>();
        if (!string.IsNullOrWhiteSpace(PublicBaseUrl))
        {
            prefixes.Add(PublicBaseUrl.TrimEnd('/'));
        }

        if (!string.IsNullOrWhiteSpace(AzureBlobConnectionString)
            && TryParseBlobEndpoint(AzureBlobConnectionString, ContainerName, out var blobBase))
        {
            prefixes.Add(blobBase);
        }

        return prefixes;
    }

    private static bool TryParseBlobEndpoint(string connectionString, string containerName, out string baseUrl)
    {
        baseUrl = string.Empty;
        var parts = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries);
        string? blobEndpoint = null;
        string? accountName = null;
        foreach (var part in parts)
        {
            var idx = part.IndexOf('=');
            if (idx <= 0)
            {
                continue;
            }

            var key = part[..idx];
            var value = part[(idx + 1)..];
            if (key.Equals("BlobEndpoint", StringComparison.OrdinalIgnoreCase))
            {
                blobEndpoint = value.TrimEnd('/');
            }
            else if (key.Equals("AccountName", StringComparison.OrdinalIgnoreCase))
            {
                accountName = value;
            }
        }

        if (blobEndpoint is null && accountName is not null)
        {
            blobEndpoint = $"https://{accountName}.blob.core.windows.net";
        }

        if (blobEndpoint is null)
        {
            return false;
        }

        baseUrl = $"{blobEndpoint}/{containerName}";
        return true;
    }
}