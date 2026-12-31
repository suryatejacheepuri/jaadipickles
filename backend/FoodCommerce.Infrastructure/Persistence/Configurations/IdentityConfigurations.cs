using FoodCommerce.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodCommerce.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", Schemas.Identity, t =>
        {
            t.HasCheckConstraint("CK_Users_AccessFailedCount", "[AccessFailedCount] >= 0");
            t.HasCheckConstraint("CK_Users_LockoutStreak", "[LockoutStreak] >= 0");
            t.HasCheckConstraint("CK_Users_MobileNumber_E164", "[MobileNumber] LIKE '+%'");
        });

        builder.Property(u => u.FullName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(254).IsRequired();
        builder.Property(u => u.NormalizedEmail).HasMaxLength(254).IsRequired();
        builder.Property(u => u.MobileNumber).HasMaxLength(16).IsUnicode(false).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(512).IsUnicode(false).IsRequired();
        builder.Property(u => u.SecurityStamp).HasMaxLength(64).IsUnicode(false).IsRequired();

        builder.HasIndex(u => u.NormalizedEmail).IsUnique();
        builder.HasIndex(u => u.MobileNumber).IsUnique();

        builder.HasMany(u => u.Roles).WithOne().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(u => u.RefreshTokens).WithOne(t => t.User).HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(u => u.Roles).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(u => u.RefreshTokens).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles", Schemas.Identity);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Name).HasMaxLength(64).IsRequired();
        builder.Property(r => r.NormalizedName).HasMaxLength(64).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(256);
        builder.HasIndex(r => r.NormalizedName).IsUnique();

        builder.HasData(
            new Role(Roles.CustomerId, Roles.Customer, "Storefront customer"),
            new Role(Roles.AdminId, Roles.Admin, "Full administrative access"),
            new Role(Roles.CatalogManagerId, Roles.CatalogManager, "Manages categories, products, pricing and banners"),
            new Role(Roles.OrderManagerId, Roles.OrderManager, "Manages orders, fulfilment and refunds"),
            new Role(Roles.StaffId, Roles.Staff, "Offline stall counter sales"));
    }
}

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles", Schemas.Identity);
        builder.HasKey(r => new { r.UserId, r.RoleId });
        builder.HasOne(r => r.Role).WithMany().HasForeignKey(r => r.RoleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => r.RoleId);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens", Schemas.Identity);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(t => t.CreatedByIp).HasMaxLength(64).IsUnicode(false);
        builder.Property(t => t.RevokedByIp).HasMaxLength(64).IsUnicode(false);
        builder.Property(t => t.UserAgent).HasMaxLength(512);
        builder.Property(t => t.RevocationReason).HasMaxLength(32).IsUnicode(false);

        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.FamilyId);
        builder.HasIndex(t => new { t.UserId, t.RevokedAtUtc });
        builder.HasIndex(t => t.ExpiresAtUtc);
    }
}

internal sealed class UserSecurityTokenConfiguration : IEntityTypeConfiguration<UserSecurityToken>
{
    public void Configure(EntityTypeBuilder<UserSecurityToken> builder)
    {
        builder.ToTable("UserSecurityTokens", Schemas.Identity);
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsUnicode(false).IsFixedLength().IsRequired();
        builder.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => new { t.UserId, t.Purpose, t.ConsumedAtUtc });
    }
}
