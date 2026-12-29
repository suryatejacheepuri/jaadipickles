using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Infrastructure.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/catalog/media")]
[Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
[RequestSizeLimit(10_485_760)]
public sealed class AdminMediaController(AdminMediaService media) : ControllerBase
{
    [HttpPost("upload")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        var result = await media.UploadCatalogImageAsync(file, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}