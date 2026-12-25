using System.Security.Claims;
using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/account/orders")]
[Authorize]
[RequireCsrfHeader]
public sealed class AccountOrdersController(IOrderService orders) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<OrderListPageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] OrderListQuery query, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await orders.ListForCustomerAsync(userId, query, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpGet("{orderId:guid}")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid orderId, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await orders.GetForCustomerAsync(userId, orderId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("{orderId:guid}/cancel")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid orderId, [FromBody] CancelOrderRequest request, CancellationToken cancellationToken)
    {
        if (!TryUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await orders.CancelForCustomerAsync(userId, orderId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    private bool TryUserId(out Guid userId) => Guid.TryParse(User.FindFirstValue("sub"), out userId);
}