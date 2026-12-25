using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Checkout;

public interface IAddressService
{
    Task<Result<IReadOnlyList<AddressDto>>> ListAsync(Guid userId, CancellationToken cancellationToken);

    Task<Result<AddressDto>> CreateAsync(Guid userId, UpsertAddressRequest request, CancellationToken cancellationToken);

    Task<Result<AddressDto>> UpdateAsync(Guid userId, Guid addressId, UpsertAddressRequest request, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid userId, Guid addressId, CancellationToken cancellationToken);

    Task<Result<AddressDto>> SetDefaultAsync(Guid userId, Guid addressId, CancellationToken cancellationToken);
}