using FoodCommerce.Domain.Common;
using FoodCommerce.Domain.Identity;

namespace FoodCommerce.Domain.Platform;

public sealed class Notification : Entity
{
    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public string Type { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string? LinkUrl { get; set; }

    public string? DataJson { get; set; }

    public bool IsRead { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? ReadAtUtc { get; set; }
}

/// <summary>Append-only security and business audit trail.</summary>
public sealed class AuditLog
{
    public long Id { get; set; }

    public Guid? UserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public string? EntityId { get; set; }

    public string? OldValuesJson { get; set; }

    public string? NewValuesJson { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public string? CorrelationId { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; }
}

/// <summary>
/// Transactional outbox. Integration events (price changed, stock changed ...) are written in the
/// same transaction as the state change and dispatched to SignalR only after commit.
/// </summary>
/// <summary>Storefront contact form submissions for kitchen / support follow-up.</summary>
public sealed class ContactMessage : Entity
{
    public string Name { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string Message { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public string? IpAddress { get; private set; }

    public string? UserAgent { get; private set; }

    public static ContactMessage Create(
        string name,
        string email,
        string message,
        DateTimeOffset createdAtUtc,
        string? ipAddress,
        string? userAgent)
    {
        return new ContactMessage
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            Message = message,
            CreatedAtUtc = createdAtUtc,
            IpAddress = ipAddress,
            UserAgent = userAgent,
        };
    }
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; }

    public string Type { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;

    public string? CorrelationId { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; }

    public DateTimeOffset? ProcessedAtUtc { get; set; }

    public int AttemptCount { get; set; }

    public DateTimeOffset? NextAttemptAtUtc { get; set; }

    public string? LastError { get; set; }
}

public static class AuditActions
{
    public const string UserRegistered = "auth.user_registered";
    public const string SignInSucceeded = "auth.sign_in_succeeded";
    public const string SignInFailed = "auth.sign_in_failed";
    public const string AccountLockedOut = "auth.account_locked_out";
    public const string RefreshTokenReuseDetected = "auth.refresh_token_reuse_detected";
    public const string SignedOut = "auth.signed_out";
    public const string EmailVerified = "auth.email_verified";
    public const string PasswordResetRequested = "auth.password_reset_requested";
    public const string PasswordReset = "auth.password_reset";

    public const string CategoryCreated = "catalog.category_created";
    public const string CategoryUpdated = "catalog.category_updated";
    public const string CategoryDeactivated = "catalog.category_deactivated";
    public const string ProductCreated = "catalog.product_created";
    public const string ProductUpdated = "catalog.product_updated";
    public const string ProductArchived = "catalog.product_archived";
    public const string VariantPriceChanged = "catalog.variant_price_changed";
    public const string VariantInventoryAdjusted = "catalog.variant_inventory_adjusted";
    public const string BannerCreated = "catalog.banner_created";
    public const string BannerUpdated = "catalog.banner_updated";
    public const string BannerDeleted = "catalog.banner_deleted";
}

public static class OutboxEventTypes
{
    public const string PriceChanged = "catalog.price_changed";
    public const string InventoryChanged = "catalog.inventory_changed";
    public const string ProductAvailabilityChanged = "catalog.product_availability_changed";
    public const string CategoryVisibilityChanged = "catalog.category_visibility_changed";
    public const string BannerChanged = "catalog.banner_changed";
}
