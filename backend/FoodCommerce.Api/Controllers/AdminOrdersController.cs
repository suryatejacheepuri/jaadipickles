using System.Globalization;
using System.Security.Claims;
using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/orders")]
[Authorize(Policy = AuthorizationPolicies.OrderRead)]
[RequireCsrfHeader]
public sealed class AdminOrdersController(IOrderService orders) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<AdminOrderListPageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] OrderListQuery query, CancellationToken cancellationToken)
    {
        var result = await orders.ListForAdminAsync(query, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpGet("export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Export(CancellationToken cancellationToken)
    {
        var rows = await orders.ExportForAdminAsync(cancellationToken);
        var bytes = CsvExport.ToUtf8BomFile(
            [
                "Order #",
                "Placed (UTC)",
                "Channel",
                "Customer",
                "Mobile",
                "Status",
                "Payment",
                "Grand total",
                "Cash",
                "UPI",
                "Served by",
                "Items",
            ],
            rows.Select(r => new List<string?>
            {
                r.OrderNumber,
                r.PlacedAtUtc.ToString("O"),
                r.Channel,
                r.CustomerName,
                r.CustomerMobile,
                r.Status,
                r.PaymentStatus,
                CsvExport.FormatDecimal(r.GrandTotal),
                CsvExport.FormatDecimal(r.OfflineCashAmount),
                CsvExport.FormatDecimal(r.OfflineUpiAmount),
                r.ServedByName ?? "",
                r.ItemCount.ToString(CultureInfo.InvariantCulture),
            }));
        var name = $"jaadi-orders-{DateTime.UtcNow:yyyyMMdd}.csv";
        return File(bytes, "text/csv", name);
    }

    [HttpGet("{orderId:guid}")]
    [ProducesResponseType<AdminOrderDetailDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid orderId, CancellationToken cancellationToken)
    {
        var result = await orders.GetForAdminAsync(orderId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPut("{orderId:guid}/fulfilment")]
    [Authorize(Policy = AuthorizationPolicies.OrderManagement)]
    [ProducesResponseType<AdminOrderDetailDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateFulfilment(
        Guid orderId,
        [FromBody] UpdateOrderFulfilmentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await orders.UpdateFulfilmentAsync(orderId, request, ActorId(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("{orderId:guid}/cancel")]
    [Authorize(Policy = AuthorizationPolicies.OrderManagement)]
    [ProducesResponseType<AdminOrderDetailDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid orderId, [FromBody] CancelOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await orders.CancelForAdminAsync(orderId, request, ActorId(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("{orderId:guid}/refunds")]
    [Authorize(Policy = AuthorizationPolicies.OrderManagement)]
    [ProducesResponseType<RefundDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refund(Guid orderId, [FromBody] RefundRequest request, CancellationToken cancellationToken)
    {
        var result = await orders.RefundForAdminAsync(orderId, request, ActorId(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    private Guid ActorId() => Guid.Parse(User.FindFirstValue("sub")!);
}