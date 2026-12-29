using FoodCommerce.Application.Common;
using FoodCommerce.Application.Media;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.Media;

public sealed class AdminMediaService(IMediaBlobStorage storage, IOptions<MediaOptions> options)
{
    public async Task<Result<MediaUploadResult>> UploadCatalogImageAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            return new Error("media_empty", "Choose an image file to upload.", ErrorType.Validation);
        }

        if (file.Length > options.Value.MaxUploadBytes)
        {
            return new Error("media_too_large", "Image exceeds the maximum upload size.", ErrorType.Validation);
        }

        var contentType = file.ContentType;
        if (string.IsNullOrWhiteSpace(contentType))
        {
            contentType = GuessContentType(file.FileName);
        }

        await using var stream = file.OpenReadStream();
        var upload = await storage.UploadCatalogImageAsync(stream, contentType, file.FileName, cancellationToken);
        if (!upload.IsSuccess)
        {
            return upload;
        }

        return upload.Value with { SizeBytes = file.Length };
    }

    private static string GuessContentType(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg",
        };
    }
}