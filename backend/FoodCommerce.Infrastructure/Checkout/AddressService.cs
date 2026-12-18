using FluentValidation;
using FoodCommerce.Application.Auth;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Commerce;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.Infrastructure.Checkout;

internal sealed class AddressService(
    IApplicationDbContext db,
    IValidator<UpsertAddressRequest> validator) : IAddressService
{
    public async Task<Result<IReadOnlyList<AddressDto>>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var list = await db.Addresses.AsNoTracking()
            .Where(a => a.UserId == userId && !a.IsDeleted)
            .OrderByDescending(a => a.IsDefault)
            .ThenByDescending(a => a.UpdatedAtUtc)
            .Select(a => Map(a))
            .ToListAsync(cancellationToken);
        return list;
    }

    public async Task<Result<AddressDto>> CreateAsync(Guid userId, UpsertAddressRequest request, CancellationToken cancellationToken)
    {
        if (await ValidateAsync(request, cancellationToken) is { } err)
        {
            return err;
        }

        var mobile = MobileNumbers.NormalizeIndian(request.MobileNumber)!;
        if (request.IsDefault)
        {
            await ClearDefaultAsync(userId, cancellationToken);
        }

        var entity = new Address
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Label = request.Label.Trim(),
            FullName = request.FullName.Trim(),
            MobileNumber = mobile,
            Line1 = request.Line1.Trim(),
            Line2 = TrimOrNull(request.Line2),
            Landmark = TrimOrNull(request.Landmark),
            City = request.City.Trim(),
            State = request.State.Trim(),
            PostalCode = request.PostalCode.Trim(),
            CountryCode = request.CountryCode,
            IsDefault = request.IsDefault,
        };
        db.Addresses.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    public async Task<Result<AddressDto>> UpdateAsync(Guid userId, Guid addressId, UpsertAddressRequest request, CancellationToken cancellationToken)
    {
        if (await ValidateAsync(request, cancellationToken) is { } err)
        {
            return err;
        }

        var entity = await db.Addresses.SingleOrDefaultAsync(a => a.Id == addressId && a.UserId == userId && !a.IsDeleted, cancellationToken);
        if (entity is null)
        {
            return new Error(CheckoutErrorCodes.AddressNotFound, "Address not found.", ErrorType.NotFound);
        }

        if (request.IsDefault && !entity.IsDefault)
        {
            await ClearDefaultAsync(userId, cancellationToken);
        }

        entity.Label = request.Label.Trim();
        entity.FullName = request.FullName.Trim();
        entity.MobileNumber = MobileNumbers.NormalizeIndian(request.MobileNumber)!;
        entity.Line1 = request.Line1.Trim();
        entity.Line2 = TrimOrNull(request.Line2);
        entity.Landmark = TrimOrNull(request.Landmark);
        entity.City = request.City.Trim();
        entity.State = request.State.Trim();
        entity.PostalCode = request.PostalCode.Trim();
        entity.CountryCode = request.CountryCode;
        entity.IsDefault = request.IsDefault;
        await db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    public async Task<Result> DeleteAsync(Guid userId, Guid addressId, CancellationToken cancellationToken)
    {
        var entity = await db.Addresses.SingleOrDefaultAsync(a => a.Id == addressId && a.UserId == userId && !a.IsDeleted, cancellationToken);
        if (entity is null)
        {
            return new Error(CheckoutErrorCodes.AddressNotFound, "Address not found.", ErrorType.NotFound);
        }

        entity.IsDeleted = true;
        entity.IsDefault = false;
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<AddressDto>> SetDefaultAsync(Guid userId, Guid addressId, CancellationToken cancellationToken)
    {
        var entity = await db.Addresses.SingleOrDefaultAsync(a => a.Id == addressId && a.UserId == userId && !a.IsDeleted, cancellationToken);
        if (entity is null)
        {
            return new Error(CheckoutErrorCodes.AddressNotFound, "Address not found.", ErrorType.NotFound);
        }

        await ClearDefaultAsync(userId, cancellationToken);
        entity.IsDefault = true;
        await db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    private async Task ClearDefaultAsync(Guid userId, CancellationToken cancellationToken)
    {
        var defaults = await db.Addresses.Where(a => a.UserId == userId && a.IsDefault && !a.IsDeleted).ToListAsync(cancellationToken);
        foreach (var a in defaults)
        {
            a.IsDefault = false;
        }
    }

    private async Task<Error?> ValidateAsync(UpsertAddressRequest request, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors.GroupBy(e => e.PropertyName).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return Error.Validation(errors);
    }

    private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static AddressDto Map(Address a) =>
        new(a.Id, a.Label, a.FullName, a.MobileNumber, a.Line1, a.Line2, a.Landmark, a.City, a.State, a.PostalCode, a.CountryCode, a.IsDefault);
}