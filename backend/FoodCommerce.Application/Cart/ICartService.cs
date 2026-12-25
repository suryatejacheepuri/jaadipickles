using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.ShoppingCart;

public sealed record CartOwner(Guid? UserId, Guid? GuestId);

public interface ICartService
{
    Task<Result<CartDto>> GetCartAsync(CartOwner owner, CancellationToken cancellationToken);

    Task<Result<CartDto>> AddItemAsync(CartOwner owner, AddCartItemRequest request, CancellationToken cancellationToken);

    Task<Result<CartDto>> UpdateItemQuantityAsync(
        CartOwner owner,
        Guid itemId,
        UpdateCartItemQuantityRequest request,
        CancellationToken cancellationToken);

    Task<Result<CartDto>> ChangeItemVariantAsync(
        CartOwner owner,
        Guid itemId,
        ChangeCartItemVariantRequest request,
        CancellationToken cancellationToken);

    Task<Result<CartDto>> RemoveItemAsync(CartOwner owner, Guid itemId, byte[] rowVersion, CancellationToken cancellationToken);

    Task<Result<CartDto>> ApplyCouponAsync(CartOwner owner, ApplyCartCouponRequest request, CancellationToken cancellationToken);

    Task<Result<CartDto>> RemoveCouponAsync(CartOwner owner, byte[] rowVersion, CancellationToken cancellationToken);

    Task<Result<CartDto>> MergeGuestCartAsync(Guid userId, Guid guestId, CancellationToken cancellationToken);

    Task<Result<CartDto>> AcknowledgePricesAsync(CartOwner owner, byte[] rowVersion, CancellationToken cancellationToken);
}