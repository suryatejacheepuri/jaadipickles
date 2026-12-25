using System.Security.Claims;
using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.Checkout;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/account/addresses")]
[Authorize]
[RequireCsrfHeader]
public sealed class AddressesController(IAddressService addresses) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AddressDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await addresses.ListAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost]
    [ProducesResponseType<AddressDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] UpsertAddressRequest request, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await addresses.CreateAsync(userId, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(List), result.Value)
            : this.ToProblem(result.Error!);
    }

    [HttpPut("{addressId:guid}")]
    [ProducesResponseType<AddressDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid addressId, [FromBody] UpsertAddressRequest request, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await addresses.UpdateAsync(userId, addressId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpDelete("{addressId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid addressId, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await addresses.DeleteAsync(userId, addressId, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    [HttpPost("{addressId:guid}/make-default")]
    [ProducesResponseType<AddressDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MakeDefault(Guid addressId, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await addresses.SetDefaultAsync(userId, addressId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    private bool TryUserId(out Guid userId) => Guid.TryParse(User.FindFirstValue("sub"), out userId);
}