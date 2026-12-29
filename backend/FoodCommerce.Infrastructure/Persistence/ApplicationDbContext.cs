using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using CommerceCart = FoodCommerce.Domain.Commerce.Cart;
using FoodCommerce.Domain.Common;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Payments;
using FoodCommerce.Domain.Platform;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace FoodCommerce.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<UserSecurityToken> UserSecurityTokens => Set<UserSecurityToken>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<TaxClass> TaxClasses => Set<TaxClass>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();

    public DbSet<Inventory> Inventory => Set<Inventory>();

    public DbSet<PriceHistory> PriceHistory => Set<PriceHistory>();

    public DbSet<AttributeDefinition> AttributeDefinitions => Set<AttributeDefinition>();

    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();

    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

    public DbSet<CategoryImage> CategoryImages => Set<CategoryImage>();

    public DbSet<CommerceCart> Carts => Set<CommerceCart>();

    public DbSet<Coupon> Coupons => Set<Coupon>();

    public DbSet<Address> Addresses => Set<Address>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();

    public DbSet<Refund> Refunds => Set<Refund>();

    public DbSet<Banner> Banners => Set<Banner>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<RateLimitCounter> RateLimitCounters => Set<RateLimitCounter>();

    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    public void ResetTracking() => ChangeTracker.Clear();

    DbSet<TEntity> IApplicationDbContext.Set<TEntity>() => Set<TEntity>();

    Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<TEntity> IApplicationDbContext.Entry<TEntity>(TEntity entity) =>
        Entry(entity);

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException
            && ex.InnerException is SqlException { Number: 2601 or 2627 } sql)
        {
            throw new UniqueConstraintViolationException("A unique constraint was violated.", ex)
            {
                ConstraintName = ExtractIndexName(sql.Message),
            };
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<string>().HaveMaxLength(256);
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IConcurrencyAware).IsAssignableFrom(entityType.ClrType) && !entityType.IsOwned())
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(IConcurrencyAware.RowVersion))
                    .IsRowVersion();
            }
        }
    }

    private static string? ExtractIndexName(string message)
    {
        // "... with unique index 'IX_Users_NormalizedEmail'." / "... constraint 'PK_...'."
        var start = message.IndexOf('\'', StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        var end = message.IndexOf('\'', start + 1);
        return end > start ? message[(start + 1)..end] : null;
    }
}
