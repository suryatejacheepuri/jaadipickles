using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Infrastructure.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FoodCommerce.Infrastructure.Persistence;

/// <summary>
/// Applies pending migrations (when enabled) and optionally bootstraps an administrator from
/// configuration. Production deployments apply migrations from a reviewed SQL script instead.
/// </summary>
public sealed partial class DatabaseInitializer(
    ApplicationDbContext db,
    Application.Common.IPasswordHasher passwordHasher,
    CatalogSeeder catalogSeeder,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (configuration.GetValue("Database:ApplyMigrationsOnStartup", false))
        {
            await db.Database.MigrateAsync(cancellationToken);
            LogMigrated(logger);
        }

        if (configuration.GetValue("Database:SeedCatalogOnStartup", false))
        {
            await catalogSeeder.SeedAsync(cancellationToken);
        }

        if (configuration.GetValue("Database:RefreshCatalogMediaOnStartup", false))
        {
            await catalogSeeder.RefreshMediaAsync(cancellationToken);
        }

        await BootstrapAdminAsync(cancellationToken);
    }

    private async Task BootstrapAdminAsync(CancellationToken cancellationToken)
    {
        var section = configuration.GetSection("BootstrapAdmin");
        var email = section["Email"];
        var password = section["Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var normalized = User.NormalizeEmail(email);
        var now = timeProvider.GetUtcNow();
        var existing = await db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, cancellationToken);

        if (existing is not null)
        {
            if (passwordHasher.Verify(existing.PasswordHash, password) == PasswordCheck.Failed)
            {
                existing.UpgradePasswordHash(passwordHasher.Hash(password));
            }

            existing.ConfirmEmail(now);
            await EnsureBootstrapAdminRolesAsync(existing, now, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            LogAdminEnsured(logger, normalized);
            return;
        }

        var admin = User.Register(
            section["FullName"] ?? "Store Administrator",
            email,
            section["MobileNumber"] ?? "+919000000000",
            passwordHasher.Hash(password),
            now);
        db.Users.Add(admin);
        admin.ConfirmEmail(now);
        await EnsureBootstrapAdminRolesAsync(admin, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        LogAdminCreated(logger, normalized);
    }

    private async Task EnsureBootstrapAdminRolesAsync(User admin, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var roleId in new[] { Roles.AdminId, Roles.CatalogManagerId, Roles.OrderManagerId, Roles.CustomerId })
        {
            if (admin.Roles.Any(r => r.RoleId == roleId))
            {
                continue;
            }

            admin.AssignRole(await db.Roles.SingleAsync(r => r.Id == roleId, cancellationToken), now);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrations applied")]
    private static partial void LogMigrated(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Bootstrap administrator {Email} created")]
    private static partial void LogAdminCreated(ILogger logger, string email);

    [LoggerMessage(Level = LogLevel.Information, Message = "Bootstrap administrator {Email} synchronized")]
    private static partial void LogAdminEnsured(ILogger logger, string email);
}