using System.Globalization;
using System.Security.Cryptography;
using FluentValidation;
using FoodCommerce.Application.Auth;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Staff;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.Infrastructure.Staff;

internal sealed class StaffCounterService(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider,
    IValidator<RecordStaffSaleRequest> saleValidator) : IStaffCounterService
{
    public async Task<Result<StaffCustomerLookupDto>> LookupCustomerByMobileAsync(string mobile, CancellationToken cancellationToken)
    {
        var normalized = MobileNumbers.NormalizeIndian(mobile);
        if (normalized is null)
        {
            return new Error(StaffErrorCodes.InvalidSale, "Enter a valid customer mobile number.", ErrorType.Validation);
        }

        var user = await db.Users.AsNoTracking()
            .Include(u => u.Roles)
            .SingleOrDefaultAsync(u => u.MobileNumber == normalized, cancellationToken);
        if (user is not null)
        {
            if (user.Roles.Any(r => r.RoleId == Roles.StaffId))
            {
                return new Error(StaffErrorCodes.CustomerNotFound, "No customer record for this number.", ErrorType.NotFound);
            }

            return new StaffCustomerLookupDto(user.FullName, normalized, "account");
        }

        var lastOrderName = await db.Orders.AsNoTracking()
            .Where(o => o.CustomerMobile == normalized && o.CustomerName != "")
            .OrderByDescending(o => o.PlacedAtUtc)
            .Select(o => o.CustomerName)
            .FirstOrDefaultAsync(cancellationToken);
        if (lastOrderName is not null)
        {
            return new StaffCustomerLookupDto(lastOrderName, normalized, "last_order");
        }

        return new Error(StaffErrorCodes.CustomerNotFound, "No previous customer found for this number.", ErrorType.NotFound);
    }

    public async Task<IReadOnlyList<StaffCatalogProductDto>> GetCatalogAsync(string? search, CancellationToken cancellationToken)
    {
        var q = db.Products.AsNoTracking()
            .Where(p => p.Status == ProductStatus.Published)
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.TaxClass)
            .Include(p => p.Variants.Where(v => v.IsActive))
            .ThenInclude(v => v.Inventory)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(p => p.Name.Contains(term) || p.Variants.Any(v => v.Sku.Contains(term)));
        }

        var products = await q
            .OrderBy(p => p.Name)
            .Take(200)
            .ToListAsync(cancellationToken);

        return products.Select(MapProduct).ToList();
    }

    public async Task<Result<StaffSaleResultDto>> RecordSaleAsync(
        Guid staffUserId,
        RecordStaffSaleRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await saleValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Error.Validation(validation.Errors.GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
        }

        var mobile = MobileNumbers.NormalizeIndian(request.CustomerMobile)!;
        var clientKey = request.IdempotencyKey.Trim().Replace("-", string.Empty, StringComparison.Ordinal);
        if (clientKey.Length > 32)
        {
            clientKey = clientKey[..32];
        }

        // Orders.IdempotencyKey is nvarchar(64); staff id (32) + client key (32) must fit.
        var idempotencyKey = $"{staffUserId:N}{clientKey}";
        var existing = await db.Orders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return new StaffSaleResultDto(
                existing.Id,
                existing.OrderNumber,
                existing.GrandTotal,
                existing.OfflineCashAmount ?? 0,
                existing.OfflineUpiAmount ?? 0,
                existing.PlacedAtUtc);
        }

        var variantIds = request.Lines.Select(l => l.VariantId).Distinct().ToList();
        var variants = await db.ProductVariants
            .Include(v => v.Product).ThenInclude(p => p.TaxClass)
            .Include(v => v.Inventory)
            .Where(v => variantIds.Contains(v.Id) && v.IsActive && v.Product.Status == ProductStatus.Published)
            .ToListAsync(cancellationToken);

        if (variants.Count != variantIds.Count)
        {
            return new Error(StaffErrorCodes.VariantNotFound, "One or more products are no longer available.", ErrorType.Validation);
        }

        foreach (var line in request.Lines)
        {
            var variant = variants.Single(v => v.Id == line.VariantId);
            var inventory = variant.Inventory;
            if (inventory is { TrackInventory: true } && inventory.QuantityOnHand < line.Quantity)
            {
                return new Error(
                    StaffErrorCodes.InsufficientInventory,
                    $"Not enough stock for {variant.Name}.",
                    ErrorType.Validation);
            }
        }

        var totals = ComputeTotals(request.Lines, variants);
        var (cash, upi) = ResolvePaymentAmounts(request, totals.GrandTotal);
        if (!AmountsMatch(cash + upi, totals.GrandTotal))
        {
            return new Error(StaffErrorCodes.InvalidSale, "Cash and UPI amounts must equal the order total.", ErrorType.Validation);
        }

        var now = timeProvider.GetUtcNow();
        var customerResult = await EnsureCustomerAsync(request.CustomerName, mobile, now, cancellationToken);
        if (!customerResult.IsSuccess)
        {
            return customerResult.Error!;
        }

        var customer = customerResult.Value!;
        var orderNumber = await GenerateOrderNumberAsync(cancellationToken);

        var order = new Order
        {
            OrderNumber = orderNumber,
            UserId = customer.Id,
            Channel = SalesChannel.OfflineCounter,
            ServedByUserId = staffUserId,
            Status = OrderStatus.PendingPayment,
            PaymentStatus = PaymentStatus.Pending,
            Currency = "INR",
            Subtotal = totals.Subtotal,
            DiscountTotal = 0,
            TaxTotal = totals.TaxTotal,
            ShippingTotal = 0,
            GrandTotal = totals.GrandTotal,
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = customer.Email,
            CustomerMobile = mobile,
            CustomerNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            IdempotencyKey = idempotencyKey,
            PlacedAtUtc = now,
            PaidAtUtc = now,
            OfflineCashAmount = cash,
            OfflineUpiAmount = upi,
            ShippingAddress = new ShippingAddressSnapshot
            {
                FullName = request.CustomerName.Trim(),
                MobileNumber = mobile,
                Line1 = "Offline stall pickup",
                City = "Stall",
                State = "—",
                PostalCode = "000000",
                CountryCode = "IN",
            },
        };

        foreach (var line in request.Lines)
        {
            var variant = variants.Single(v => v.Id == line.VariantId);
            var unitPrice = variant.EffectivePrice;
            var taxRate = variant.Product.TaxClass?.RatePercent ?? 0;
            var lineSubtotal = unitPrice * line.Quantity;
            var taxAmount = Math.Round(lineSubtotal * taxRate / 100m, 2, MidpointRounding.AwayFromZero);
            order.Items.Add(new OrderItem
            {
                ProductId = variant.ProductId,
                VariantId = variant.Id,
                ProductName = variant.Product.Name,
                VariantName = variant.Name,
                Sku = variant.Sku,
                ImageUrl = null,
                UnitBasePrice = variant.BasePrice,
                UnitPrice = unitPrice,
                Quantity = line.Quantity,
                TaxRatePercent = taxRate,
                TaxAmount = taxAmount,
                DiscountAmount = 0,
                LineTotal = lineSubtotal + taxAmount,
                PriceVersion = variant.PriceVersion,
            });

            if (variant.Inventory is { } inventory)
            {
                OrderStateMachine.CommitInventoryOnCapture(inventory, line.Quantity);
            }
        }

        OrderStateMachine.MarkPaid(order, now);
        order.Status = OrderStatus.Delivered;
        order.DeliveredAtUtc = now;

        var paymentMethod = request.PaymentMode switch
        {
            OfflinePaymentMode.Cash => "offline_cash",
            OfflinePaymentMode.Upi => "offline_upi",
            _ => "offline_mixed",
        };

        var payment = new Payment
        {
            Order = order,
            Provider = "Offline",
            Amount = order.GrandTotal,
            Currency = order.Currency,
            Status = PaymentAttemptStatus.Captured,
            AttemptNumber = 1,
            Method = paymentMethod,
            CapturedAtUtc = now,
        };
        payment.Transactions.Add(new PaymentTransaction
        {
            Type = PaymentTransactionType.Capture,
            Amount = order.GrandTotal,
            Status = "captured",
            ReceivedAtUtc = now,
            ProcessedAtUtc = now,
            RawPayload = $"{{\"cash\":{cash},\"upi\":{upi}}}",
        });

        db.Orders.Add(order);
        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);

        return new StaffSaleResultDto(order.Id, order.OrderNumber, order.GrandTotal, cash, upi, order.PlacedAtUtc);
    }

    private async Task<Result<User>> EnsureCustomerAsync(string name, string mobile, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var existing = await db.Users
            .Include(u => u.Roles).ThenInclude(r => r.Role)
            .SingleOrDefaultAsync(u => u.MobileNumber == mobile, cancellationToken);
        if (existing is not null)
        {
            if (existing.Roles.Any(r => r.RoleId == Roles.StaffId))
            {
                return new Error(StaffErrorCodes.InvalidSale, "This mobile number belongs to a staff account.", ErrorType.Validation);
            }

            existing.UpdateWalkInProfile(name, now);
            return existing;
        }

        var hash = passwordHasher.Hash(Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        var user = User.RegisterWalkInCustomer(name, mobile, hash, now);
        var customerRole = await db.Roles.SingleAsync(r => r.Id == Roles.CustomerId, cancellationToken);
        user.AssignRole(customerRole, now);
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return user;
    }

    private static bool AmountsMatch(decimal left, decimal right) =>
        Math.Abs(left - right) <= 0.01m;

    private static (decimal Subtotal, decimal TaxTotal, decimal GrandTotal) ComputeTotals(
        IReadOnlyList<StaffSaleLineRequest> lines,
        IReadOnlyList<ProductVariant> variants)
    {
        decimal subtotal = 0;
        decimal taxTotal = 0;
        foreach (var line in lines)
        {
            var variant = variants.Single(v => v.Id == line.VariantId);
            var unitPrice = variant.EffectivePrice;
            var lineSubtotal = unitPrice * line.Quantity;
            var taxRate = variant.Product.TaxClass?.RatePercent ?? 0;
            var tax = Math.Round(lineSubtotal * taxRate / 100m, 2, MidpointRounding.AwayFromZero);
            subtotal += lineSubtotal;
            taxTotal += tax;
        }

        return (subtotal, taxTotal, subtotal + taxTotal);
    }

    private static (decimal Cash, decimal Upi) ResolvePaymentAmounts(RecordStaffSaleRequest request, decimal grandTotal) =>
        request.PaymentMode switch
        {
            OfflinePaymentMode.Cash => (grandTotal, 0),
            OfflinePaymentMode.Upi => (0, grandTotal),
            OfflinePaymentMode.Mixed => (
                Math.Round(request.CashAmount ?? 0, 2, MidpointRounding.AwayFromZero),
                Math.Round(request.UpiAmount ?? 0, 2, MidpointRounding.AwayFromZero)),
            _ => (0, 0),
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

    private static StaffCatalogProductDto MapProduct(Product product)
    {
        var variants = product.Variants
            .Where(v => v.IsActive)
            .OrderBy(v => v.NetWeightGrams ?? int.MaxValue)
            .ThenBy(v => v.DisplayOrder)
            .Select(v =>
            {
                var onHand = v.Inventory?.QuantityOnHand ?? 0;
                var track = v.Inventory?.TrackInventory ?? false;
                var inStock = !track || onHand > 0;
                var taxRate = product.TaxClass?.RatePercent ?? 0;
                return new StaffCatalogVariantDto(
                    v.Id,
                    v.Name,
                    v.Sku,
                    v.NetWeightGrams,
                    v.EffectivePrice,
                    taxRate,
                    track,
                    onHand,
                    inStock);
            })
            .ToList();

        var imageUrl = product.Images
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.DisplayOrder)
            .Select(i => i.Url)
            .FirstOrDefault();

        return new StaffCatalogProductDto(
            product.Id,
            product.Name,
            product.Slug,
            product.Category.Name,
            imageUrl,
            variants);
    }
}