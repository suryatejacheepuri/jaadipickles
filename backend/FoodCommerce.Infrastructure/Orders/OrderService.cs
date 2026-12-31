using FluentValidation;
using FoodCommerce.Application.Admin;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Orders;
using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Payments;
using FoodCommerce.Infrastructure.Checkout;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.Infrastructure.Orders;

internal sealed class OrderService(
    IApplicationDbContext db,
    TimeProvider timeProvider,
    IPaymentService payments,
    IValidator<CancelOrderRequest> cancelValidator,
    IValidator<UpdateOrderFulfilmentRequest> fulfilmentValidator,
    IValidator<OrderListQuery> listQueryValidator) : IOrderService
{
    public async Task<Result<OrderListPageDto>> ListForCustomerAsync(Guid userId, OrderListQuery query, CancellationToken cancellationToken)
    {
        if (await ValidateListQueryAsync(query, cancellationToken) is { } err)
        {
            return err;
        }

        var q = db.Orders.AsNoTracking().Where(o => o.UserId == userId);
        q = ApplyFilters(q, query);
        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(o => o.PlacedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(o => new OrderListItemDto(
                o.Id,
                o.OrderNumber,
                o.Status.ToString(),
                o.PaymentStatus.ToString(),
                o.GrandTotal,
                o.Currency,
                o.Items.Count,
                o.PlacedAtUtc,
                o.EstimatedDeliveryDate))
            .ToListAsync(cancellationToken);

        return new OrderListPageDto(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<OrderDetailDto>> GetForCustomerAsync(Guid userId, Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .SingleOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
        if (order is null)
        {
            return new Error(OrderErrorCodes.NotFound, "Order not found.", ErrorType.NotFound);
        }

        return await MapDetailAsync(order, cancellationToken);
    }

    public async Task<Result<OrderDetailDto>> CancelForCustomerAsync(
        Guid userId,
        Guid orderId,
        CancelOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (await ValidateCancelAsync(request, cancellationToken) is { } err)
        {
            return err;
        }

        var order = await db.Orders.Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
        if (order is null)
        {
            return new Error(OrderErrorCodes.NotFound, "Order not found.", ErrorType.NotFound);
        }

        if (!OrderStateMachine.CanCustomerCancel(order.Status, order.PaymentStatus))
        {
            return new Error(OrderErrorCodes.CancelNotAllowed, "This order cannot be cancelled.", ErrorType.Validation);
        }

        return await CancelOrderAsync(order, request.Reason, userId, cancellationToken);
    }

    public async Task<Result<AdminOrderListPageDto>> ListForAdminAsync(OrderListQuery query, CancellationToken cancellationToken)
    {
        if (await ValidateListQueryAsync(query, cancellationToken) is { } err)
        {
            return err;
        }

        var q = db.Orders.AsNoTracking().AsQueryable();
        q = ApplyFilters(q, query);
        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(o => o.PlacedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(o => new AdminOrderListItemDto(
                o.Id,
                o.OrderNumber,
                o.CustomerName,
                o.CustomerEmail,
                o.CustomerMobile,
                o.Channel.ToString(),
                o.OfflineCashAmount,
                o.OfflineUpiAmount,
                o.ServedByUser != null ? o.ServedByUser.FullName : null,
                o.Status.ToString(),
                o.PaymentStatus.ToString(),
                o.GrandTotal,
                o.Currency,
                o.Items.Count,
                o.PlacedAtUtc))
            .ToListAsync(cancellationToken);

        return new AdminOrderListPageDto(items, query.Page, query.PageSize, total);
    }

    public async Task<IReadOnlyList<AdminOrderExportRowDto>> ExportForAdminAsync(CancellationToken cancellationToken) =>
        await db.Orders.AsNoTracking()
            .OrderByDescending(o => o.PlacedAtUtc)
            .Take(10_000)
            .Select(o => new AdminOrderExportRowDto(
                o.OrderNumber,
                o.PlacedAtUtc,
                o.Channel.ToString(),
                o.CustomerName,
                o.CustomerMobile,
                o.Status.ToString(),
                o.PaymentStatus.ToString(),
                o.GrandTotal,
                o.OfflineCashAmount ?? 0,
                o.OfflineUpiAmount ?? 0,
                o.ServedByUser != null ? o.ServedByUser.FullName : null,
                o.Items.Count))
            .ToListAsync(cancellationToken);

    public async Task<Result<AdminOrderDetailDto>> GetForAdminAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return new Error(OrderErrorCodes.NotFound, "Order not found.", ErrorType.NotFound);
        }

        var detail = await MapDetailAsync(order, cancellationToken);
        if (!detail.IsSuccess)
        {
            return detail.Error!;
        }

        return new AdminOrderDetailDto(
            detail.Value!,
            order.CustomerName,
            order.CustomerEmail,
            order.CustomerMobile,
            order.RowVersion);
    }

    public async Task<Result<AdminOrderDetailDto>> UpdateFulfilmentAsync(
        Guid orderId,
        UpdateOrderFulfilmentRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        if (await ValidateFulfilmentAsync(request, cancellationToken) is { } err)
        {
            return err;
        }

        if (!OrderStateMachine.TryParseStatus(request.Status, out var toStatus)
            || !OrderStateMachine.IsFulfilmentStatus(toStatus))
        {
            return new Error(OrderErrorCodes.StatusTransition, "Invalid fulfilment status.", ErrorType.Validation);
        }

        var order = await db.Orders.Include(o => o.Items).Include(o => o.StatusHistory)
            .SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return new Error(OrderErrorCodes.NotFound, "Order not found.", ErrorType.NotFound);
        }

        if (order.PaymentStatus is not PaymentStatus.Paid and not PaymentStatus.PartiallyRefunded)
        {
            return new Error(OrderErrorCodes.StatusTransition, "Only paid orders can be fulfilled.", ErrorType.Validation);
        }

        if (!OrderStateMachine.CanTransitionFulfilment(order.Status, toStatus))
        {
            return new Error(OrderErrorCodes.StatusTransition, "That status change is not allowed.", ErrorType.Validation);
        }

        if (!order.RowVersion.SequenceEqual(request.RowVersion))
        {
            return new Error(OrderErrorCodes.ConcurrencyConflict, "Order was updated by someone else. Refresh and try again.", ErrorType.Conflict);
        }

        var now = timeProvider.GetUtcNow();
        OrderStateMachine.ApplyFulfilmentUpdate(
            order,
            toStatus,
            actorUserId,
            now,
            request.Note,
            request.Carrier,
            request.TrackingNumber,
            request.TrackingUrl,
            request.EstimatedDeliveryDate);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ResetTracking();
            return new Error(OrderErrorCodes.ConcurrencyConflict, "Order was updated by someone else. Refresh and try again.", ErrorType.Conflict);
        }

        return await GetForAdminAsync(orderId, cancellationToken);
    }

    public async Task<Result<AdminOrderDetailDto>> CancelForAdminAsync(
        Guid orderId,
        CancelOrderRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        if (await ValidateCancelAsync(request, cancellationToken) is { } err)
        {
            return err;
        }

        var order = await db.Orders.Include(o => o.Items).Include(o => o.StatusHistory)
            .SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return new Error(OrderErrorCodes.NotFound, "Order not found.", ErrorType.NotFound);
        }

        if (!OrderStateMachine.CanAdminCancel(order.Status))
        {
            return new Error(OrderErrorCodes.CancelNotAllowed, "This order cannot be cancelled.", ErrorType.Validation);
        }

        var detail = await CancelOrderAsync(order, request.Reason, actorUserId, cancellationToken);
        if (!detail.IsSuccess)
        {
            return detail.Error!;
        }

        return await GetForAdminAsync(orderId, cancellationToken);
    }

    public async Task<Result<RefundDto>> RefundForAdminAsync(
        Guid orderId,
        RefundRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken) =>
        await payments.RefundAsync(orderId, request, actorUserId, cancellationToken);

    private async Task<Result<OrderDetailDto>> CancelOrderAsync(
        Order order,
        string reason,
        Guid? actorUserId,
        CancellationToken cancellationToken)
    {
        var captured = order.PaymentStatus is PaymentStatus.Paid or PaymentStatus.PartiallyRefunded;
        var now = timeProvider.GetUtcNow();
        OrderStateMachine.Cancel(order, now, reason, actorUserId);

        foreach (var item in order.Items)
        {
            var inventory = await db.Inventory.SingleOrDefaultAsync(i => i.VariantId == item.VariantId, cancellationToken);
            if (inventory is not null)
            {
                OrderStateMachine.RestoreInventoryOnCancel(inventory, item.Quantity, captured);
            }
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ResetTracking();
            return new Error(OrderErrorCodes.ConcurrencyConflict, "Order was updated by someone else. Refresh and try again.", ErrorType.Conflict);
        }

        db.ResetTracking();
        var reloaded = await db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .SingleAsync(o => o.Id == order.Id, cancellationToken);
        return await MapDetailAsync(reloaded, cancellationToken);
    }

    private async Task<Result<OrderDetailDto>> MapDetailAsync(Order order, CancellationToken cancellationToken)
    {
        var refunds = await db.Refunds.AsNoTracking()
            .Where(r => r.OrderId == order.Id)
            .OrderByDescending(r => r.ProcessedAtUtc)
            .Select(r => new OrderRefundDto(r.Id, r.Amount, r.Status.ToString(), r.Reason ?? string.Empty, r.ProcessedAtUtc))
            .ToListAsync(cancellationToken);

        var timeline = order.StatusHistory
            .OrderBy(h => h.ChangedAtUtc)
            .Select(h => new OrderStatusEventDto(
                h.FromStatus?.ToString(),
                h.ToStatus.ToString(),
                h.Note,
                h.ChangedAtUtc))
            .ToList();

        return new OrderDetailDto(
            FoodCommerce.Infrastructure.Checkout.CheckoutService.MapOrderSummary(order),
            order.CustomerNote,
            order.PaidAtUtc,
            refunds,
            timeline,
            OrderStateMachine.CanCustomerCancel(order.Status, order.PaymentStatus));
    }

    private static IQueryable<Order> ApplyFilters(IQueryable<Order> query, OrderListQuery filters)
    {
        if (!string.IsNullOrWhiteSpace(filters.Search))
        {
            var term = filters.Search.Trim();
            query = query.Where(o =>
                o.OrderNumber.Contains(term)
                || o.CustomerName.Contains(term)
                || o.CustomerEmail.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filters.Status)
            && OrderStateMachine.TryParseStatus(filters.Status, out var status))
        {
            query = query.Where(o => o.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(filters.PaymentStatus)
            && Enum.TryParse<PaymentStatus>(filters.PaymentStatus, ignoreCase: true, out var paymentStatus))
        {
            query = query.Where(o => o.PaymentStatus == paymentStatus);
        }

        return query;
    }

    private async Task<Error?> ValidateListQueryAsync(OrderListQuery query, CancellationToken cancellationToken) =>
        await ValidateAsync(listQueryValidator, query, cancellationToken);

    private async Task<Error?> ValidateCancelAsync(CancelOrderRequest request, CancellationToken cancellationToken) =>
        await ValidateAsync(cancelValidator, request, cancellationToken);

    private async Task<Error?> ValidateFulfilmentAsync(UpdateOrderFulfilmentRequest request, CancellationToken cancellationToken) =>
        await ValidateAsync(fulfilmentValidator, request, cancellationToken);

    private static async Task<Error?> ValidateAsync<T>(IValidator<T> validator, T instance, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(instance, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors.GroupBy(e => e.PropertyName).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return Error.Validation(errors);
    }
}