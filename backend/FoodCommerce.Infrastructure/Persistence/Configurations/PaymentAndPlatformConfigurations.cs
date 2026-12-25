using FoodCommerce.Domain.Payments;
using FoodCommerce.Domain.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodCommerce.Infrastructure.Persistence.Configurations;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", Schemas.Payments, t =>
        {
            t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0");
            t.HasCheckConstraint("CK_Payments_Attempt", "[AttemptNumber] >= 1");
        });
        builder.Property(p => p.Provider).HasMaxLength(32).IsUnicode(false).IsRequired();
        builder.Property(p => p.ProviderOrderId).HasMaxLength(64).IsUnicode(false);
        builder.Property(p => p.ProviderPaymentId).HasMaxLength(64).IsUnicode(false);
        builder.Property(p => p.Currency).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(p => p.Method).HasMaxLength(32);
        builder.Property(p => p.FailureCode).HasMaxLength(64);
        builder.Property(p => p.FailureReason).HasMaxLength(500);
        builder.HasOne(p => p.Order).WithMany().HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(p => p.ProviderOrderId).IsUnique().HasFilter("[ProviderOrderId] IS NOT NULL");
        builder.HasIndex(p => p.ProviderPaymentId).IsUnique().HasFilter("[ProviderPaymentId] IS NOT NULL");
        builder.HasIndex(p => new { p.OrderId, p.AttemptNumber }).IsUnique();
        builder.HasIndex(p => new { p.Status, p.CreatedAtUtc });
    }
}

internal sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions", Schemas.Payments);
        builder.Property(t => t.ProviderEventId).HasMaxLength(128).IsUnicode(false);
        builder.Property(t => t.EventName).HasMaxLength(64).IsUnicode(false);
        builder.Property(t => t.ProviderPaymentId).HasMaxLength(64).IsUnicode(false);
        builder.Property(t => t.Status).HasMaxLength(32);
        builder.Property(t => t.RawPayload).HasColumnType(Schemas.LongText);
        builder.Property(t => t.ProcessingError).HasMaxLength(1000);
        builder.HasOne(t => t.Payment).WithMany(p => p.Transactions).HasForeignKey(t => t.PaymentId).OnDelete(DeleteBehavior.Cascade);

        // Webhook deduplication: the same provider event can only be recorded once.
        builder.HasIndex(t => t.ProviderEventId).IsUnique().HasFilter("[ProviderEventId] IS NOT NULL");
        builder.HasIndex(t => new { t.PaymentId, t.ReceivedAtUtc });
    }
}

internal sealed class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> builder)
    {
        builder.ToTable("Refunds", Schemas.Payments, t => t.HasCheckConstraint("CK_Refunds_Amount", "[Amount] > 0"));
        builder.Property(r => r.ProviderRefundId).HasMaxLength(64).IsUnicode(false);
        builder.Property(r => r.Currency).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(r => r.Reason).HasMaxLength(500);
        builder.Property(r => r.IdempotencyKey).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(r => r.FailureReason).HasMaxLength(500);
        builder.HasOne(r => r.Payment).WithMany(p => p.Refunds).HasForeignKey(r => r.PaymentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Order).WithMany().HasForeignKey(r => r.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => r.ProviderRefundId).IsUnique().HasFilter("[ProviderRefundId] IS NOT NULL");
        builder.HasIndex(r => r.IdempotencyKey).IsUnique();
        builder.HasIndex(r => r.PaymentId);
        builder.HasIndex(r => r.OrderId);
    }
}

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", Schemas.Platform);
        builder.Property(n => n.Type).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(n => n.Title).HasMaxLength(160).IsRequired();
        builder.Property(n => n.Message).HasMaxLength(1000).IsRequired();
        builder.Property(n => n.LinkUrl).HasMaxLength(1024);
        builder.Property(n => n.DataJson).HasColumnType(Schemas.LongText);
        builder.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAtUtc }).IsDescending(false, false, true);
    }
}

internal sealed class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> builder)
    {
        builder.ToTable("ContactMessages", Schemas.Platform);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Name).HasMaxLength(120).IsRequired();
        builder.Property(m => m.Email).HasMaxLength(254).IsUnicode(false).IsRequired();
        builder.Property(m => m.Message).HasMaxLength(4000).IsRequired();
        builder.Property(m => m.IpAddress).HasMaxLength(64).IsUnicode(false);
        builder.Property(m => m.UserAgent).HasMaxLength(512);
        builder.HasIndex(m => m.CreatedAtUtc);
        builder.HasIndex(m => m.Email);
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs", Schemas.Platform);
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).UseIdentityColumn();
        builder.Property(a => a.Action).HasMaxLength(100).IsUnicode(false).IsRequired();
        builder.Property(a => a.EntityType).HasMaxLength(100).IsUnicode(false);
        builder.Property(a => a.EntityId).HasMaxLength(64).IsUnicode(false);
        builder.Property(a => a.OldValuesJson).HasColumnType(Schemas.LongText);
        builder.Property(a => a.NewValuesJson).HasColumnType(Schemas.LongText);
        builder.Property(a => a.IpAddress).HasMaxLength(64).IsUnicode(false);
        builder.Property(a => a.UserAgent).HasMaxLength(512);
        builder.Property(a => a.CorrelationId).HasMaxLength(64).IsUnicode(false);
        builder.HasIndex(a => new { a.UserId, a.OccurredAtUtc });
        builder.HasIndex(a => new { a.EntityType, a.EntityId });
        builder.HasIndex(a => new { a.Action, a.OccurredAtUtc });
    }
}

internal sealed class RateLimitCounterConfiguration : IEntityTypeConfiguration<RateLimitCounter>
{
    public void Configure(EntityTypeBuilder<RateLimitCounter> builder)
    {
        builder.ToTable("RateLimitCounters", Schemas.Platform, t =>
            t.HasCheckConstraint("CK_RateLimitCounters_PermitCount", "[PermitCount] >= 0"));
        builder.HasKey(r => r.PartitionKey);
        builder.Property(r => r.PartitionKey).HasMaxLength(256).IsUnicode(false);
        builder.Property(r => r.WindowSeconds).IsRequired();
        builder.Property(r => r.PermitCount).IsRequired();
        builder.Property(r => r.WindowStartUtc).IsRequired();
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages", Schemas.Platform);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Type).HasMaxLength(200).IsUnicode(false).IsRequired();
        builder.Property(m => m.PayloadJson).HasColumnType(Schemas.LongText).IsRequired();
        builder.Property(m => m.CorrelationId).HasMaxLength(64).IsUnicode(false);
        builder.Property(m => m.LastError).HasMaxLength(2000);

        // Dispatcher polls only unprocessed messages; the filtered index keeps that scan tiny.
        builder.HasIndex(m => new { m.NextAttemptAtUtc, m.OccurredAtUtc })
            .HasFilter("[ProcessedAtUtc] IS NULL")
            .HasDatabaseName("IX_OutboxMessages_Pending");
    }
}
