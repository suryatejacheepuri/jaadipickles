using System.Security.Claims;
using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.ShoppingCart;
using FoodCommerce.Application.Commerce;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Api.Controllers;

public sealed record CartRowVersionBody(byte[] RowVersion);

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/cart")]
[RequireCsrfHeader]
public sealed class CartController(
    ICartService cartService,
    GuestCartCookie guestCookie,
    IOptions<CommerceCartOptions> cartOptions,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var owner = ResolveOwner(createGuest: false);
        var result = await cartService.GetCartAsync(owner, cancellationToken);
        return Ok(result.Value);
    }

    [HttpPost("items")]
    [AllowAnonymous]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
  [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddItem([FromBody] AddCartItemRequest request, CancellationToken cancellationToken)
    {
        var owner = ResolveOwner(createGuest: true);
        var result = await cartService.AddItemAsync(owner, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPatch("items/{itemId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateQuantity(
        Guid itemId,
        [FromBody] UpdateCartItemQuantityRequest request,
        CancellationToken cancellationToken)
    {
        var owner = ResolveOwner(createGuest: false);
        var result = await cartService.UpdateItemQuantityAsync(owner, itemId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPut("items/{itemId:guid}/variant")]
    [AllowAnonymous]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeVariant(
        Guid itemId,
        [FromBody] ChangeCartItemVariantRequest request,
        CancellationToken cancellationToken)
    {
        var owner = ResolveOwner(createGuest: false);
        var result = await cartService.ChangeItemVariantAsync(owner, itemId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpDelete("items/{itemId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveItem(
        Guid itemId,
        [FromBody] CartRowVersionBody? body,
        CancellationToken cancellationToken)
    {
        var owner = ResolveOwner(createGuest: false);
        var result = await cartService.RemoveItemAsync(owner, itemId, body?.RowVersion ?? [], cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("coupon")]
    [AllowAnonymous]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ApplyCoupon([FromBody] ApplyCartCouponRequest request, CancellationToken cancellationToken)
    {
        var owner = ResolveOwner(createGuest: false);
        var result = await cartService.ApplyCouponAsync(owner, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpDelete("coupon")]
    [AllowAnonymous]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveCoupon([FromBody] CartRowVersionBody? body, CancellationToken cancellationToken)
    {
        var owner = ResolveOwner(createGuest: false);
        var result = await cartService.RemoveCouponAsync(owner, body?.RowVersion ?? [], cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("acknowledge-prices")]
    [AllowAnonymous]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AcknowledgePrices([FromBody] CartRowVersionBody body, CancellationToken cancellationToken)
    {
        var owner = ResolveOwner(createGuest: false);
        var result = await cartService.AcknowledgePricesAsync(owner, body.RowVersion, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("merge")]
    [Authorize]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MergeGuestCart([FromBody] MergeGuestCartRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
        {
            return Unauthorized();
        }

        var result = await cartService.MergeGuestCartAsync(userId, request.GuestId, cancellationToken);
        if (result.IsSuccess)
        {
            guestCookie.Clear(Response);
        }

        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    private CartOwner ResolveOwner(bool createGuest)
    {
        if (User.Identity?.IsAuthenticated == true && Guid.TryParse(User.FindFirstValue("sub"), out var userId))
        {
            return new CartOwner(userId, null);
        }

        var guestId = guestCookie.Read(Request) ?? GuestCartHeader.Read(Request);
        if (guestId is null && createGuest)
        {
            guestId = Guid.NewGuid();
            var expires = timeProvider.GetUtcNow().AddDays(cartOptions.Value.GuestLifetimeDays);
            guestCookie.Write(Response, guestId.Value, expires);
        }

        return new CartOwner(null, guestId);
    }
}