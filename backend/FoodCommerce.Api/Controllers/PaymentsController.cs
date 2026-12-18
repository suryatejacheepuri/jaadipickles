using System.Security.Claims;
using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/payments")]
[RequireCsrfHeader]
public sealed class PaymentsController(IPaymentService payments) : ControllerBase
{
    [HttpPost("verify")]
    [Authorize]
    [ProducesResponseType<PaymentStatusDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Verify([FromBody] VerifyPaymentRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
        {
            return Unauthorized();
        }

        var result = await payments.VerifyCheckoutAsync(userId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

  [HttpPost("orders/{orderId:guid}/complete-simulated")]
    [Authorize]
    [ProducesResponseType<PaymentStatusDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CompleteSimulated(Guid orderId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
        {
            return Unauthorized();
        }

        var result = await payments.CompleteSimulatedPaymentAsync(userId, orderId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("orders/{orderId:guid}/refunds")]
    [Authorize(Policy = AuthorizationPolicies.OrderManagement)]
    [ProducesResponseType<RefundDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refund(Guid orderId, [FromBody] RefundRequest request, CancellationToken cancellationToken)
    {
        Guid? adminId = Guid.TryParse(User.FindFirstValue("sub"), out var uid) ? uid : null;
        var result = await payments.RefundAsync(orderId, request, adminId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}