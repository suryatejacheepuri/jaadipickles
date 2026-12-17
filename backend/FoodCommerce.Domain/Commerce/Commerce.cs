using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Common;
using FoodCommerce.Domain.Identity;

namespace FoodCommerce.Domain.Commerce;

public sealed class Cart : AuditableEntity, IConcurrencyAware
{
    /// <summary>Owner for authenticated carts (one active cart per user).</summary>
    public Guid? UserId { get; set; }

    public User? User { get; set; }

    /// <summary>Opaque identifier for guest carts, merged into the user cart at sign-in.</summary>
    public Guid? GuestId { get; set; }

    public Guid? CouponId { get; set; }

    public Coupon? Coupon { get; set; }

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public List<CartItem> Items { get; } = [];
}

public sealed class CartItem : Entity
{
    public Guid CartId { get; set; }

    public Cart Cart { get; set; } = null!;

    public Guid VariantId { get; set; }

    public ProductVariant Variant { get; set; } = null!;

    public int Quantity { get; set; }

    /// <summary>Price the customer last saw; compared with the live price to surface changes. Never charged.</summary>
    public decimal LastSeenUnitPrice { get; set; }

    public int LastSeenPriceVersion { get; set; }

    public DateTimeOffset AddedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }
}

public sealed class Address : AuditableEntity
{
    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public string Label { get; set; } = "Home";

    public string FullName { get; set; } = string.Empty;

    public string MobileNumber { get; set; } = string.Empty;

    public string Line1 { get; set; } = string.Empty;

    public string? Line2 { get; set; }

    public string? Landmark { get; set; }

    public string City { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public string PostalCode { get; set; } = string.Empty;

    public string CountryCode { get; set; } = "IN";

    public bool IsDefault { get; set; }

    /// <summary>Soft delete: orders keep their own address snapshot, so deletion never alters history.</summary>
    public bool IsDeleted { get; set; }
}

public sealed class Wishlist : AuditableEntity
{
    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public List<WishlistItem> Items { get; } = [];
}

public sealed class WishlistItem : Entity
{
    public Guid WishlistId { get; set; }

    public Wishlist Wishlist { get; set; } = null!;

    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public Guid? VariantId { get; set; }

    public ProductVariant? Variant { get; set; }

    public DateTimeOffset AddedAtUtc { get; set; }
}

public enum CouponDiscountType
{
    Percentage = 1,
    FixedAmount = 2,
    FreeShipping = 3,
}

public sealed class Coupon : AuditableEntity, IConcurrencyAware
{
    public string Code { get; set; } = string.Empty;

    public string? Description { get; set; }

    public CouponDiscountType DiscountType { get; set; }

    public decimal DiscountValue { get; set; }

    public decimal? MaxDiscountAmount { get; set; }

    public decimal? MinOrderAmount { get; set; }

    public DateTimeOffset? StartsAtUtc { get; set; }

    public DateTimeOffset? EndsAtUtc { get; set; }

    public int? UsageLimit { get; set; }

    public int UsageCount { get; set; }

    public int? PerUserLimit { get; set; }

    public bool IsActive { get; set; } = true;

    public byte[] RowVersion { get; set; } = [];
}

public enum BannerPlacement
{
    HomeHero = 1,
    HomePromo = 2,
    CategoryTop = 3,
    Announcement = 4,
}

public sealed class Banner : AuditableEntity
{
    public BannerPlacement Placement { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Subtitle { get; set; }

    public string? CallToActionText { get; set; }

    public string? LinkUrl { get; set; }

    public string DesktopImageUrl { get; set; } = string.Empty;

    public string? MobileImageUrl { get; set; }

    public string AltText { get; set; } = string.Empty;

    /// <summary>Optional category scope for <see cref="BannerPlacement.CategoryTop"/>.</summary>
    public Guid? CategoryId { get; set; }

    public Category? Category { get; set; }

    public int DisplayOrder { get; set; }

    public DateTimeOffset? StartsAtUtc { get; set; }

    public DateTimeOffset? EndsAtUtc { get; set; }

    public bool IsActive { get; set; } = true;
}
