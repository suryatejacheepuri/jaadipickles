using System.Globalization;
using FluentValidation;
using FoodCommerce.Application.Auth;
using FoodCommerce.Application.Cart;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Application.Commerce;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Payments;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.Checkout;

internal sealed class CheckoutService(
    IApplicationDbContext db,
    TimeProvider timeProvider,
    IOptions<CommerceCartOptions> cartOptions,
    IRazorpayClient razorpay,
    IAddressService addresses,
    IValidator<PlaceOrderRequest> placeValidator) : ICheckoutService
{
    private readonly CommerceCartOptions _cartOptions = cartOptions.Value;

    public async Task<Result<CheckoutPreviewDto>> GetPreviewAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return new Error("auth.user_not_found", "Account not found.", ErrorType.NotFound);
        }

        var evaluated = await CheckoutCartEvaluator.EvaluateAsync(db, userId, null, _cartOptions, cancellationToken);
        if (!evaluated.IsSuccess)
        {
            return evaluated.Error!;
        }

        var cartDto = ToCartDto(evaluated.Value!);
        var addresses = await db.Addresses.AsNoTracking()
            .Where(a => a.UserId == userId && !a.IsDeleted)
            .OrderByDescending(a => a.IsDefault)
            .Select(a => AddressService.Map(a))
            .ToListAsync(cancellationToken);

        return new CheckoutPreviewDto(cartDto, addresses, user.FullName, user.Email, user.MobileNumber);
    }

    public async Task<Result<CheckoutSessionDto>> PlaceOrderAsync(Guid userId, PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        if (await ValidatePlaceAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var existing = await db.Orders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.UserId == userId && o.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return await LoadSessionAsync(userId, existing.Id, cancellationToken);
        }

        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return new Error("auth.user_not_found", "Account not found.", ErrorType.NotFound);
        }

        var evaluated = await CheckoutCartEvaluator.EvaluateAsync(db, userId, request.CartRowVersion, _cartOptions, cancellationToken);
        if (!evaluated.IsSuccess)
        {
            return evaluated.Error!;
        }

        var eval = evaluated.Value!;
        var shipping = await ResolveShippingAsync(userId, request.Address, cancellationToken);
        if (!shipping.IsSuccess)
        {
            return shipping.Error!;
        }

        var now = timeProvider.GetUtcNow();
        var orderNumber = await GenerateOrderNumberAsync(cancellationToken);
        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = orderNumber,
            UserId = userId,
            Status = OrderStatus.PendingPayment,
            PaymentStatus = PaymentStatus.Pending,
            Currency = eval.Totals.Currency,
            Subtotal = eval.Totals.Subtotal,
            DiscountTotal = eval.Totals.DiscountTotal,
            TaxTotal = eval.Totals.TaxTotal,
            ShippingTotal = eval.Totals.DeliveryTotal,
            GrandTotal = eval.Totals.GrandTotal,
            CouponId = eval.Cart.CouponId,
            CouponCode = eval.Totals.CouponCode,
            CustomerName = user.FullName,
            CustomerEmail = user.Email,
            CustomerMobile = user.MobileNumber,
            ShippingAddress = shipping.Value!,
            CustomerNote = string.IsNullOrWhiteSpace(request.CustomerNote) ? null : request.CustomerNote.Trim(),
            IdempotencyKey = request.IdempotencyKey.Trim(),
            PlacedAtUtc = now,
        };

        foreach (var line in eval.Lines)
        {
            var cartItem = eval.Cart.Items.Single(i => i.Id == line.Line.Id);
            var variant = cartItem.Variant;
            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                ProductId = line.Line.ProductId,
                VariantId = line.Line.VariantId,
                ProductName = line.Line.ProductName,
                VariantName = line.Line.VariantName,
                Sku = line.Line.Sku,
                ImageUrl = line.Line.ImageUrl,
                UnitBasePrice = variant.BasePrice,
                UnitPrice = line.Line.UnitPrice,
                Quantity = line.Line.Quantity,
                TaxRatePercent = variant.Product.TaxClass?.RatePercent ?? 0,
                TaxAmount = line.Line.LineTax,
                DiscountAmount = line.Line.LineDiscount,
                LineTotal = line.Line.LineTotal,
                PriceVersion = line.Line.PriceVersion,
            });
        }

        await ReserveInventoryAsync(eval, cancellationToken);

        if (eval.Cart.CouponId is { } couponId)
        {
            var coupon = await db.Coupons.SingleAsync(c => c.Id == couponId, cancellationToken);
            coupon.UsageCount += 1;
        }

        eval.Cart.Items.Clear();
        eval.Cart.CouponId = null;
        eval.Cart.UpdatedAtUtc = now;

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Amount = order.GrandTotal,
            Currency = order.Currency,
            Status = PaymentAttemptStatus.Created,
            AttemptNumber = 1,
        };

        db.Orders.Add(order);
        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);

        return await StartRazorpayAsync(order, payment, user, cancellationToken);
    }

    public async Task<Result<CheckoutSessionDto>> RetryPaymentAsync(Guid userId, Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
        if (order is null)
        {
            return new Error(CheckoutErrorCodes.OrderNotFound, "Order not found.", ErrorType.NotFound);
        }

        if (!OrderStateMachine.CanRetryPayment(order.Status, order.PaymentStatus))
        {
            return new Error(CheckoutErrorCodes.OrderNotPayable, "This order cannot accept another payment attempt.", ErrorType.Validation);
        }

        var lastPayment = await db.Payments.Where(p => p.OrderId == orderId).OrderByDescending(p => p.AttemptNumber).FirstAsync(cancellationToken);
        if (!PaymentStateMachine.CanStartNewAttempt(lastPayment.Status))
        {
            return new Error(CheckoutErrorCodes.OrderNotPayable, "Wait for the current payment attempt to finish.", ErrorType.Conflict);
        }

        if (lastPayment.Status is PaymentAttemptStatus.Created or PaymentAttemptStatus.Attempted)
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId, cancellationToken);
            return await StartRazorpayAsync(order, lastPayment, user, cancellationToken);
        }

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Amount = order.GrandTotal,
            Currency = order.Currency,
            Status = PaymentAttemptStatus.Created,
            AttemptNumber = lastPayment.AttemptNumber + 1,
        };
        order.Status = OrderStatus.PendingPayment;
        order.PaymentStatus = PaymentStatus.Pending;
        order.CancelledAtUtc = null;
        order.CancellationReason = null;
        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);

        var customer = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId, cancellationToken);
        return await StartRazorpayAsync(order, payment, customer, cancellationToken);
    }

    public async Task<Result<PaymentStatusDto>> GetPaymentStatusAsync(Guid userId, Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
        if (order is null)
        {
            return new Error(CheckoutErrorCodes.OrderNotFound, "Order not found.", ErrorType.NotFound);
        }

        var payment = await db.Payments.AsNoTracking().Where(p => p.OrderId == orderId).OrderByDescending(p => p.AttemptNumber).FirstOrDefaultAsync(cancellationToken);
        return MapStatus(order, payment);
    }

    private async Task<Result<CheckoutSessionDto>> LoadSessionAsync(Guid userId, Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
        if (order is null)
        {
            return new Error(CheckoutErrorCodes.OrderNotFound, "Order not found.", ErrorType.NotFound);
        }

        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            return new Error(CheckoutErrorCodes.OrderNotPayable, "This order is already paid.", ErrorType.Conflict);
        }

        var payment = await db.Payments.Where(p => p.OrderId == orderId).OrderByDescending(p => p.AttemptNumber).FirstAsync(cancellationToken);
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId, cancellationToken);
        return await StartRazorpayAsync(order, payment, user, cancellationToken);
    }

    private async Task<Result<CheckoutSessionDto>> StartRazorpayAsync(Order order, Payment payment, User user, CancellationToken cancellationToken)
    {
        var amountPaise = ToPaise(order.GrandTotal);
        var receipt = order.OrderNumber;
        var rpOrder = await razorpay.CreateOrderAsync(
            new RazorpayOrderRequest(amountPaise, order.Currency, receipt, order.Id.ToString()),
            cancellationToken);

        payment.ProviderOrderId = rpOrder.Id;
        payment.Status = PaymentAttemptStatus.Attempted;
        payment.Transactions.Add(new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            PaymentId = payment.Id,
            Type = PaymentTransactionType.ProviderOrderCreated,
            ProviderEventId = $"order:{rpOrder.Id}",
            EventName = "order.created",
            Amount = order.GrandTotal,
            Status = rpOrder.Status,
            SignatureVerified = true,
            ReceivedAtUtc = timeProvider.GetUtcNow(),
            ProcessedAtUtc = timeProvider.GetUtcNow(),
        });

        await db.SaveChangesAsync(cancellationToken);

        return new CheckoutSessionDto(
            order.Id,
            order.OrderNumber,
            payment.Id,
            payment.AttemptNumber,
            razorpay.CheckoutMode,
            razorpay.KeyId,
            rpOrder.Id,
            amountPaise,
            order.Currency,
            user.FullName,
            user.Email,
            user.MobileNumber,
            MapOrderSummary(order));
    }

    private async Task ReserveInventoryAsync(CheckoutCartEvaluator.EvaluatedCart eval, CancellationToken cancellationToken)
    {
        foreach (var line in eval.Lines)
        {
            var inventory = await db.Inventory.SingleOrDefaultAsync(i => i.VariantId == line.Line.VariantId, cancellationToken);
            if (inventory is { TrackInventory: true })
            {
                if (inventory.QuantityOnHand - inventory.QuantityReserved < line.Line.Quantity)
                {
                    throw new InvalidOperationException("Inventory changed during checkout.");
                }

                inventory.QuantityReserved += line.Line.Quantity;
            }
        }
    }

    private async Task<Result<ShippingAddressSnapshot>> ResolveShippingAsync(
        Guid userId,
        CheckoutAddressSelection selection,
        CancellationToken cancellationToken)
    {
        if (selection.AddressId is { } addressId)
        {
            var saved = await db.Addresses.AsNoTracking()
                .SingleOrDefaultAsync(a => a.Id == addressId && a.UserId == userId && !a.IsDeleted, cancellationToken);
            if (saved is null)
            {
                return new Error(CheckoutErrorCodes.AddressNotFound, "Delivery address not found.", ErrorType.NotFound);
            }

            return ToSnapshot(saved);
        }

        var req = selection.NewAddress!;
        var mobile = MobileNumbers.NormalizeIndian(req.MobileNumber)!;
        if (selection.SaveNewAddress)
        {
            var created = await addresses.CreateAsync(userId, req, cancellationToken);
            if (!created.IsSuccess)
            {
                return created.Error!;
            }
        }

        return new ShippingAddressSnapshot
        {
            FullName = req.FullName.Trim(),
            MobileNumber = mobile,
            Line1 = req.Line1.Trim(),
            Line2 = string.IsNullOrWhiteSpace(req.Line2) ? null : req.Line2.Trim(),
            Landmark = string.IsNullOrWhiteSpace(req.Landmark) ? null : req.Landmark.Trim(),
            City = req.City.Trim(),
            State = req.State.Trim(),
            PostalCode = req.PostalCode.Trim(),
            CountryCode = req.CountryCode,
        };
    }

    private static ShippingAddressSnapshot ToSnapshot(Address a) =>
        new()
        {
            FullName = a.FullName,
            MobileNumber = a.MobileNumber,
            Line1 = a.Line1,
            Line2 = a.Line2,
            Landmark = a.Landmark,
            City = a.City,
            State = a.State,
            PostalCode = a.PostalCode,
            CountryCode = a.CountryCode,
        };

    private async Task<string> GenerateOrderNumberAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var suffix = Random.Shared.Next(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
            var number = $"JP-{timeProvider.GetUtcNow():yyyyMMdd}-{suffix}";
            if (!await db.Orders.AnyAsync(o => o.OrderNumber == number, cancellationToken))
            {
                return number;
            }
        }

        return $"JP-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
    }

    private async Task<Error?> ValidatePlaceAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await placeValidator.ValidateAsync(request, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors.GroupBy(e => e.PropertyName).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return Error.Validation(errors);
    }

    private static CartDto ToCartDto(CheckoutCartEvaluator.EvaluatedCart eval) =>
        new(
            eval.Cart.Id,
            eval.Cart.RowVersion,
            eval.Lines.Select(l => l.Line).ToList(),
            eval.Totals,
            [],
            eval.Lines.Sum(l => l.Line.Quantity));

    internal static int ToPaise(decimal amountInr) => (int)Math.Round(amountInr * 100m, MidpointRounding.AwayFromZero);

    internal static PaymentStatusDto MapStatus(Order order, Payment? payment) =>
        new(
            order.Id,
            order.OrderNumber,
            order.Status.ToString(),
            order.PaymentStatus.ToString(),
            payment?.Status.ToString(),
            order.PaymentStatus == PaymentStatus.Paid,
            OrderStateMachine.CanRetryPayment(order.Status, order.PaymentStatus),
            MapOrderSummary(order));

    internal static CheckoutOrderSummaryDto MapOrderSummary(Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.Status.ToString(),
            order.PaymentStatus.ToString(),
            new CartTotalsDto(
                order.Subtotal,
                order.DiscountTotal,
                order.TaxTotal,
                order.ShippingTotal,
                order.GrandTotal,
                order.Currency,
                order.CouponCode,
                order.ShippingTotal == 0),
            order.Items.Select(i => new CheckoutOrderLineDto(
                i.ProductName,
                i.VariantName,
                i.Sku,
                i.ImageUrl,
                i.Quantity,
                i.UnitPrice,
                i.LineTotal)).ToList(),
            new ShippingAddressDto(
                order.ShippingAddress.FullName,
                order.ShippingAddress.MobileNumber,
                order.ShippingAddress.Line1,
                order.ShippingAddress.Line2,
                order.ShippingAddress.Landmark,
                order.ShippingAddress.City,
                order.ShippingAddress.State,
                order.ShippingAddress.PostalCode,
                order.ShippingAddress.CountryCode),
            order.PlacedAtUtc,
            order.EstimatedDeliveryDate,
            order.Carrier,
            order.TrackingNumber,
            order.TrackingUrl,
            order.DeliveredAtUtc,
            order.CancelledAtUtc,
            order.CancellationReason);
}