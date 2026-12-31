using FoodCommerce.Application.Admin;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Orders;

public interface IOrderService
{
    Task<Result<OrderListPageDto>> ListForCustomerAsync(Guid userId, OrderListQuery query, CancellationToken cancellationToken);

    Task<Result<OrderDetailDto>> GetForCustomerAsync(Guid userId, Guid orderId, CancellationToken cancellationToken);

    Task<Result<OrderDetailDto>> CancelForCustomerAsync(Guid userId, Guid orderId, CancelOrderRequest request, CancellationToken cancellationToken);

    Task<Result<AdminOrderListPageDto>> ListForAdminAsync(OrderListQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminOrderExportRowDto>> ExportForAdminAsync(CancellationToken cancellationToken);

    Task<Result<AdminOrderDetailDto>> GetForAdminAsync(Guid orderId, CancellationToken cancellationToken);

    Task<Result<AdminOrderDetailDto>> UpdateFulfilmentAsync(
        Guid orderId,
        UpdateOrderFulfilmentRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task<Result<AdminOrderDetailDto>> CancelForAdminAsync(
        Guid orderId,
        CancelOrderRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task<Result<RefundDto>> RefundForAdminAsync(
        Guid orderId,
        RefundRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);
}