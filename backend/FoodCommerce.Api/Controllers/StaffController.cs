using System.Security.Claims;
using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.Staff;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/staff")]
[Authorize(Policy = AuthorizationPolicies.StaffCounter)]
public sealed class StaffController(IStaffCounterService counter) : ControllerBase
{
    [HttpGet("catalog")]
    [ProducesResponseType<IReadOnlyList<StaffCatalogProductDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Catalog([FromQuery] string? q, CancellationToken cancellationToken) =>
        Ok(await counter.GetCatalogAsync(q, cancellationToken));

    [HttpGet("customers/lookup")]
    [ProducesResponseType<StaffCustomerLookupDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LookupCustomer([FromQuery] string mobile, CancellationToken cancellationToken)
    {
        var result = await counter.LookupCustomerByMobileAsync(mobile, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("sales")]
    [ProducesResponseType<StaffSaleResultDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RecordSale([FromBody] RecordStaffSaleRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var staffUserId))
        {
            return Unauthorized();
        }

        var result = await counter.RecordSaleAsync(staffUserId, request, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result.Error!);
    }
}