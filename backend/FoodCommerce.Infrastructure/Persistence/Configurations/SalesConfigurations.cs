using FoodCommerce.Domain.Commerce;
using CommerceCart = FoodCommerce.Domain.Commerce.Cart;
using FoodCommerce.Domain.Ordering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodCommerce.Infrastructure.Persistence.Configurations;

internal sealed class CartConfiguration : IEntityTypeConfiguration<CommerceCart>
{
    public void Configure(EntityTypeBuilder<CommerceCart> builder)
    {
        builder.ToTable("Carts", Schemas.Sales, t =>
            t.HasCheckConstraint("CK_Carts_Owner", "[UserId] IS NOT NULL OR [GuestId] IS NOT NULL"));
        builder.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(c => c.Coupon).WithMany().HasForeignKey(c => c.CouponId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(c => c.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
        builder.HasIndex(c => c.GuestId).IsUnique().HasFilter("[GuestId] IS NOT NULL");
        builder.HasIndex(c => c.ExpiresAtUtc);
    }
}

internal sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("CartItems", Schemas.Sales, t =>
            t.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0 AND [Quantity] <= 100"));
        builder.HasOne(i => i.Cart).WithMany(c => c.Items).HasForeignKey(i => i.CartId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(i => i.Variant).WithMany().HasForeignKey(i => i.VariantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(i => new { i.CartId, i.VariantId }).IsUnique();
        builder.HasIndex(i => i.VariantId);
    }
}

internal sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.ToTable("Addresses", Schemas.Sales);
        builder.Property(a => a.Label).HasMaxLength(32).IsRequired();
        builder.Property(a => a.FullName).HasMaxLength(100).IsRequired();
        builder.Property(a => a.MobileNumber).HasMaxLength(16).IsUnicode(false).IsRequired();
        builder.Property(a => a.Line1).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Line2).HasMaxLength(200);
        builder.Property(a => a.Landmark).HasMaxLength(120);
        builder.Property(a => a.City).HasMaxLength(100).IsRequired();
        builder.Property(a => a.State).HasMaxLength(100).IsRequired();
        builder.Property(a => a.PostalCode).HasMaxLength(10).IsUnicode(false).IsRequired();
        builder.Property(a => a.CountryCode).HasMaxLength(2).IsUnicode(false).IsFixedLength().IsRequired();
        builder.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(a => new { a.UserId, a.IsDeleted, a.IsDefault });
    }
}

internal sealed class WishlistConfiguration : IEntityTypeConfiguration<Wishlist>
{
    public void Configure(EntityTypeBuilder<Wishlist> builder)
    {
        builder.ToTable("Wishlists", Schemas.Sales);
        builder.HasOne(w => w.User).WithMany().HasForeignKey(w => w.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(w => w.UserId).IsUnique();
    }
}

internal sealed class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
{
    public void Configure(EntityTypeBuilder<WishlistItem> builder)
    {
        builder.ToTable("WishlistItems", Schemas.Sales);
        builder.HasOne(i => i.Wishlist).WithMany(w => w.Items).HasForeignKey(i => i.WishlistId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.Variant).WithMany().HasForeignKey(i => i.VariantId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(i => new { i.WishlistId, i.ProductId }).IsUnique();
        builder.HasIndex(i => i.ProductId);
    }
}

internal sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable("Coupons", Schemas.Marketing, t =>
        {
            t.HasCheckConstraint("CK_Coupons_Value", "[DiscountValue] >= 0");
            t.HasCheckConstraint("CK_Coupons_Percentage", "[DiscountType] <> 'Percentage' OR [DiscountValue] <= 100");
            t.HasCheckConstraint("CK_Coupons_Usage", "[UsageCount] >= 0 AND ([UsageLimit] IS NULL OR [UsageCount] <= [UsageLimit])");
            t.HasCheckConstraint("CK_Coupons_Window", "[StartsAtUtc] IS NULL OR [EndsAtUtc] IS NULL OR [StartsAtUtc] < [EndsAtUtc]");
        });
        builder.Property(c => c.Code).HasMaxLength(32).IsUnicode(false).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(500);
        builder.HasIndex(c => c.Code).IsUnique();
        builder.HasIndex(c => new { c.IsActive, c.EndsAtUtc });
    }
}

internal sealed class BannerConfiguration : IEntityTypeConfiguration<Banner>
{
    public void Configure(EntityTypeBuilder<Banner> builder)
    {
        builder.ToTable("Banners", Schemas.Marketing, t =>
            t.HasCheckConstraint("CK_Banners_Window", "[StartsAtUtc] IS NULL OR [EndsAtUtc] IS NULL OR [StartsAtUtc] < [EndsAtUtc]"));
        builder.Property(b => b.Title).HasMaxLength(160).IsRequired();
        builder.Property(b => b.Subtitle).HasMaxLength(320);
        builder.Property(b => b.CallToActionText).HasMaxLength(60);
        builder.Property(b => b.LinkUrl).HasMaxLength(1024);
        builder.Property(b => b.DesktopImageUrl).HasMaxLength(1024).IsRequired();
        builder.Property(b => b.MobileImageUrl).HasMaxLength(1024);
        builder.Property(b => b.AltText).HasMaxLength(256).IsRequired();
        builder.HasOne(b => b.Category).WithMany().HasForeignKey(b => b.CategoryId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(b => new { b.Placement, b.IsActive, b.DisplayOrder });
        builder.HasIndex(b => b.CategoryId);
    }
}

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", Schemas.Sales, t =>
        {
            t.HasCheckConstraint("CK_Orders_Amounts_NonNegative", "[Subtotal] >= 0 AND [DiscountTotal] >= 0 AND [TaxTotal] >= 0 AND [ShippingTotal] >= 0 AND [GrandTotal] >= 0");
        });

        builder.Property(o => o.OrderNumber).HasMaxLength(32).IsUnicode(false).IsRequired();
        builder.Property(o => o.Currency).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(o => o.CouponCode).HasMaxLength(32).IsUnicode(false);
        builder.Property(o => o.CustomerName).HasMaxLength(100).IsRequired();
        builder.Property(o => o.CustomerEmail).HasMaxLength(254).IsRequired();
        builder.Property(o => o.CustomerMobile).HasMaxLength(16).IsUnicode(false).IsRequired();
        builder.Property(o => o.CustomerNote).HasMaxLength(500);
        builder.Property(o => o.IdempotencyKey).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(o => o.CancellationReason).HasMaxLength(500);
        builder.Property(o => o.Carrier).HasMaxLength(64);
        builder.Property(o => o.TrackingNumber).HasMaxLength(64);
        builder.Property(o => o.TrackingUrl).HasMaxLength(1024);

        builder.OwnsOne(o => o.ShippingAddress, a =>
        {
            a.Property(x => x.FullName).HasColumnName("ShipTo_FullName").HasMaxLength(100).IsRequired();
            a.Property(x => x.MobileNumber).HasColumnName("ShipTo_MobileNumber").HasMaxLength(16).IsUnicode(false).IsRequired();
            a.Property(x => x.Line1).HasColumnName("ShipTo_Line1").HasMaxLength(200).IsRequired();
            a.Property(x => x.Line2).HasColumnName("ShipTo_Line2").HasMaxLength(200);
            a.Property(x => x.Landmark).HasColumnName("ShipTo_Landmark").HasMaxLength(120);
            a.Property(x => x.City).HasColumnName("ShipTo_City").HasMaxLength(100).IsRequired();
            a.Property(x => x.State).HasColumnName("ShipTo_State").HasMaxLength(100).IsRequired();
            a.Property(x => x.PostalCode).HasColumnName("ShipTo_PostalCode").HasMaxLength(10).IsUnicode(false).IsRequired();
            a.Property(x => x.CountryCode).HasColumnName("ShipTo_CountryCode").HasMaxLength(2).IsUnicode(false).IsFixedLength().IsRequired();
        });
        builder.Navigation(o => o.ShippingAddress).IsRequired();

        builder.Property(o => o.Channel).HasConversion<string>().HasMaxLength(32);
        builder.Property(o => o.OfflineCashAmount).HasPrecision(18, 2);
        builder.Property(o => o.OfflineUpiAmount).HasPrecision(18, 2);

        builder.HasOne(o => o.User).WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.ServedByUser).WithMany().HasForeignKey(o => o.ServedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Coupon).WithMany().HasForeignKey(o => o.CouponId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => o.OrderNumber).IsUnique();
        builder.HasIndex(o => new { o.Channel, o.PlacedAtUtc }).IsDescending(false, true);
        builder.HasIndex(o => o.ServedByUserId);
        builder.HasIndex(o => new { o.UserId, o.IdempotencyKey }).IsUnique();
        builder.HasIndex(o => new { o.UserId, o.PlacedAtUtc }).IsDescending(false, true);
        builder.HasIndex(o => new { o.Status, o.PlacedAtUtc }).IsDescending(false, true);
        builder.HasIndex(o => new { o.PaymentStatus, o.PlacedAtUtc });
        builder.HasIndex(o => o.CouponId);
    }
}

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems", Schemas.Sales, t =>
        {
            t.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_OrderItems_Amounts", "[UnitPrice] >= 0 AND [LineTotal] >= 0 AND [TaxAmount] >= 0 AND [DiscountAmount] >= 0");
        });
        builder.Property(i => i.ProductName).HasMaxLength(200).IsRequired();
        builder.Property(i => i.VariantName).HasMaxLength(100).IsRequired();
        builder.Property(i => i.Sku).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(i => i.ImageUrl).HasMaxLength(1024);
        builder.Property(i => i.TaxRatePercent).HasPrecision(5, 2);
        builder.HasOne(i => i.Order).WithMany(o => o.Items).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.Variant).WithMany().HasForeignKey(i => i.VariantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(i => i.OrderId);
        builder.HasIndex(i => i.ProductId);
        builder.HasIndex(i => i.VariantId);
    }
}

internal sealed class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("OrderStatusHistory", Schemas.Sales);
        builder.Property(h => h.Note).HasMaxLength(500);
        builder.HasOne(h => h.Order).WithMany(o => o.StatusHistory).HasForeignKey(h => h.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(h => new { h.OrderId, h.ChangedAtUtc });
    }
}
