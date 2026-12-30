using Asp.Versioning;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/storefront/catalog-media")]
[AllowAnonymous]
public sealed class StorefrontCatalogMediaController(
    ICatalogBlobReader blobReader,
    IOptions<MediaOptions> mediaOptions) : ControllerBase
{
    [HttpGet("{*blobName}")]
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Get(string blobName, CancellationToken cancellationToken)
    {
        if (!CatalogBlobPathRules.IsSafeCatalogBlobPath(blobName, mediaOptions.Value))
        {
            return NotFound();
        }

        var result = await blobReader.OpenCatalogBlobAsync(blobName, cancellationToken);
        if (!result.IsSuccess)
        {
            return result.Error!.Type == ErrorType.NotFound ? NotFound() : BadRequest();
        }

        var open = result.Value!;
        Response.Headers[HeaderNames.CacheControl] = "public,max-age=86400";
        if (!string.IsNullOrEmpty(open.ETag))
        {
            Response.Headers[HeaderNames.ETag] = open.ETag;
        }

        return File(open.Content, open.ContentType);
    }
}