using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FoodCommerce.Infrastructure.Persistence;

/// <summary>Used only by <c>dotnet ef</c> tooling to build the model for migrations.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("FOODCOMMERCE_MIGRATIONS_CONNECTION")
            ?? "Server=localhost,1433;Database=FoodCommerce;Integrated Security=false;TrustServerCertificate=true";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", Schemas.Platform))
            .Options;
        return new ApplicationDbContext(options);
    }
}
