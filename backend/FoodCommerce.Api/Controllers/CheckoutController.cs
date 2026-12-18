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
[Route("api/v{version:apiVersion}/checkout")]
[Authorize]
[RequireCsrfHeader]
public sealed class CheckoutController(ICheckoutService checkout) : ControllerBase
{
    [HttpGet("preview")]
    [ProducesResponseType<CheckoutPreviewDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview(CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await checkout.GetPreviewAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("orders")]
    [ProducesResponseType<CheckoutSessionDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await checkout.PlaceOrderAsync(userId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("orders/{orderId:guid}/retry-payment")]
    [ProducesResponseType<CheckoutSessionDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RetryPayment(Guid orderId, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await checkout.RetryPaymentAsync(userId, orderId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpGet("orders/{orderId:guid}/payment-status")]
    [ProducesResponseType<PaymentStatusDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PaymentStatus(Guid orderId, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await checkout.GetPaymentStatusAsync(userId, orderId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    private bool TryUserId(out Guid userId) => Guid.TryParse(User.FindFirstValue("sub"), out userId);
}