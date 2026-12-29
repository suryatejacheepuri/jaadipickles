using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using CommerceCart = FoodCommerce.Domain.Commerce.Cart;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Payments;
using FoodCommerce.Domain.Platform;
using Banner = FoodCommerce.Domain.Commerce.Banner;
using Coupon = FoodCommerce.Domain.Commerce.Coupon;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace FoodCommerce.Application.Common;

/// <summary>
/// Unit of work over the relational store. Application services query through LINQ projections
/// and commit with <see cref="SaveChangesAsync"/>, which runs in a single transaction.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }

    DbSet<Role> Roles { get; }

    DbSet<RefreshToken> RefreshTokens { get; }

    DbSet<UserSecurityToken> UserSecurityTokens { get; }

    DbSet<Category> Categories { get; }

    DbSet<TaxClass> TaxClasses { get; }

    DbSet<Product> Products { get; }

    DbSet<ProductVariant> ProductVariants { get; }

    DbSet<Inventory> Inventory { get; }

    DbSet<PriceHistory> PriceHistory { get; }

    DbSet<AttributeDefinition> AttributeDefinitions { get; }

    DbSet<ProductAttribute> ProductAttributes { get; }

    DbSet<ProductImage> ProductImages { get; }

    DbSet<CategoryImage> CategoryImages { get; }

    DbSet<CommerceCart> Carts { get; }

    DbSet<Coupon> Coupons { get; }

    DbSet<Address> Addresses { get; }

    DbSet<global::FoodCommerce.Domain.Ordering.Order> Orders { get; }

    DbSet<Payment> Payments { get; }

    DbSet<PaymentTransaction> PaymentTransactions { get; }

    DbSet<Refund> Refunds { get; }

    DbSet<Banner> Banners { get; }

    DbSet<AuditLog> AuditLogs { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    DbSet<RateLimitCounter> RateLimitCounters { get; }

    DbSet<ContactMessage> ContactMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Discards all tracked entities, e.g. before retrying after an optimistic concurrency conflict.</summary>
    void ResetTracking();

    DbSet<TEntity> Set<TEntity>() where TEntity : class;

    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
}

/// <summary>Thrown by the persistence layer when a unique index rejects a write (e.g. a registration race).</summary>
public sealed class UniqueConstraintViolationException : Exception
{
    public UniqueConstraintViolationException()
    {
    }

    public UniqueConstraintViolationException(string message)
        : base(message)
    {
    }

    public UniqueConstraintViolationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public string? ConstraintName { get; init; }
}

public enum PasswordCheck
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2,
}

public interface IPasswordHasher
{
    string Hash(string password);

    PasswordCheck Verify(string passwordHash, string providedPassword);

    /// <summary>
    /// Performs work equivalent to a verification so that unknown-account sign-ins take the same
    /// time as wrong-password sign-ins (prevents account enumeration by timing).
    /// </summary>
    void PerformDummyVerification(string providedPassword);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAtUtc);

public interface IAccessTokenIssuer
{
    AccessToken Issue(User user, IReadOnlyCollection<string> roles);
}

/// <summary>Generates high-entropy opaque tokens and the one-way hashes that are persisted.</summary>
public interface ISecureTokenService
{
    string GenerateToken();

    string Hash(string token);
}

public interface IEmailSender
{
    Task SendEmailVerificationAsync(string toEmail, string fullName, Uri verificationLink, CancellationToken cancellationToken);

    Task SendPasswordResetAsync(string toEmail, string fullName, Uri resetLink, CancellationToken cancellationToken);
}

/// <summary>Information about the calling client, captured at the edge for auditing.</summary>
public sealed record ClientContext(string? IpAddress, string? UserAgent, string? CorrelationId = null);
