using System.Collections.Concurrent;
using System.Security.Cryptography;
using FoodCommerce.Application.Common;
using FoodCommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;

namespace FoodCommerce.IntegrationTests.Infrastructure;

/// <summary>
/// One SQL Server container for the whole test run. Each API configuration gets its own database,
/// created by the real EF Core migrations on startup.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private readonly ConcurrentDictionary<string, ApiFactory> _factories = new();

    public Task InitializeAsync() => _container.StartAsync();

    public async Task DisposeAsync()
    {
        foreach (var factory in _factories.Values)
        {
            await factory.DisposeAsync();
        }

        await _container.DisposeAsync();
    }

    /// <summary>Returns a cached API host for the named configuration.</summary>
    public ApiFactory GetApi(string name, IReadOnlyDictionary<string, string?>? overrides = null) =>
        _factories.GetOrAdd(name, n =>
        {
            var connectionString = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_container.GetConnectionString())
            {
                InitialCatalog = $"FoodCommerce_{n}",
            }.ConnectionString;
            return new ApiFactory(connectionString, overrides ?? new Dictionary<string, string?>());
        });
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "Database";
}

public sealed class ApiFactory(string connectionString, IReadOnlyDictionary<string, string?> overrides)
    : WebApplicationFactory<Program>
{
    public CapturingEmailSender Emails { get; } = new();

    public HttpClient CreateApiClient() => CreateClientInternal(handleCookies: false);

    /// <summary>Anonymous guest carts rely on the guest-cart cookie surviving across requests.</summary>
    public HttpClient CreateCartApiClient() => CreateClientInternal(handleCookies: true);

    private HttpClient CreateClientInternal(bool handleCookies)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = handleCookies,
            AllowAutoRedirect = false,
        });
        client.DefaultRequestHeaders.Add("X-Requested-With", "JaadiPickles");
        return client;
    }

    public async Task WithDbAsync(Func<ApplicationDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:FoodCommerce"] = connectionString,
            ["Database:ApplyMigrationsOnStartup"] = "true",
            ["Jwt:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["Email:Provider"] = "Capture",
            ["PasswordHashing:Iterations"] = "10000",
            ["Auth:PublicAppUrl"] = "https://shop.test",
            ["Auth:RefreshTokenReuseGracePeriod"] = "00:00:00",
            ["RateLimiting:Global:PermitLimit"] = "100000",
            ["RateLimiting:Login:PermitLimit"] = "100000",
            ["RateLimiting:Register:PermitLimit"] = "100000",
            ["RateLimiting:Refresh:PermitLimit"] = "100000",
            ["RateLimiting:Sensitive:PermitLimit"] = "100000",
            ["RateLimiting:LoginPerEmail:PermitLimit"] = "100000",
            ["RateLimiting:UseSqlServerStore"] = "false",
            ["Serilog:MinimumLevel:Default"] = "Warning",
        };
        foreach (var (key, value) in overrides)
        {
            settings[key] = value;
        }

        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }
}

public sealed record CapturedEmail(string To, string Kind, Uri Link)
{
    public string Token => System.Web.HttpUtility.ParseQueryString(Link.Query)["token"]!;
}

public sealed class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<CapturedEmail> _sent = new();

    public IReadOnlyList<CapturedEmail> Sent => [.. _sent];

    public CapturedEmail Last(string to, string kind) =>
        Sent.Last(e => string.Equals(e.To, to, StringComparison.OrdinalIgnoreCase) && e.Kind == kind);

    public Task SendEmailVerificationAsync(string toEmail, string fullName, Uri verificationLink, CancellationToken cancellationToken)
    {
        _sent.Enqueue(new CapturedEmail(toEmail, "verify", verificationLink));
        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(string toEmail, string fullName, Uri resetLink, CancellationToken cancellationToken)
    {
        _sent.Enqueue(new CapturedEmail(toEmail, "reset", resetLink));
        return Task.CompletedTask;
    }
}
