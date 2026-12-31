using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/staff")]
[Authorize(Policy = AuthorizationPolicies.Admin)]
public sealed class AdminStaffController(IAdminStaffService staff) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AdminStaffListItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await staff.ListAsync(cancellationToken));

    [HttpPost]
    [ProducesResponseType<AdminStaffListItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateStaffRequest request, CancellationToken cancellationToken)
    {
        var result = await staff.CreateAsync(request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(List), result.Value)
            : this.ToProblem(result.Error!);
    }

    [HttpPost("{staffId:guid}/suspend")]
    [ProducesResponseType<AdminStaffListItemDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Suspend(Guid staffId, CancellationToken cancellationToken)
    {
        var result = await staff.SuspendAsync(staffId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("{staffId:guid}/reactivate")]
    [ProducesResponseType<AdminStaffListItemDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reactivate(Guid staffId, CancellationToken cancellationToken)
    {
        var result = await staff.ReactivateAsync(staffId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPut("{staffId:guid}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(
        Guid staffId,
        [FromBody] ResetStaffPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await staff.ResetPasswordAsync(staffId, request, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }
}