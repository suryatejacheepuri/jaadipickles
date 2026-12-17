using System.Security.Claims;
using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/account")]
[Authorize]
[Produces("application/json")]
public sealed class AccountController(IAuthService authService) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType<UserProfile>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
        {
            return Unauthorized();
        }

        var result = await authService.GetProfileAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}

/// <summary>Minimal admin surface used to prove role-based protection ahead of the Phase 3 admin panel.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/system")]
[Authorize(Policy = AuthorizationPolicies.Admin)]
[Produces("application/json")]
public sealed class AdminSystemController(IHostEnvironment environment, TimeProvider timeProvider) : ControllerBase
{
    public sealed record SystemStatus(string Environment, string Version, DateTimeOffset ServerTimeUtc);

    [HttpGet("status")]
    [ProducesResponseType<SystemStatus>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult Status() =>
        Ok(new SystemStatus(
            environment.EnvironmentName,
            typeof(Program).Assembly.GetName().Version?.ToString() ?? "0.0.0",
            timeProvider.GetUtcNow()));
}
