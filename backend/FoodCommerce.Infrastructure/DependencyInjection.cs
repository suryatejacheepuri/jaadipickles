using System.Security.Cryptography;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Admin;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Application.Orders;
using FoodCommerce.Application.Payments;
using FoodCommerce.Application.ShoppingCart;
using FoodCommerce.Application.Catalog;
using FoodCommerce.Application.Commerce;
using FoodCommerce.Infrastructure.Admin;
using FoodCommerce.Infrastructure.Checkout;
using FoodCommerce.Infrastructure.Catalog;
using FoodCommerce.Infrastructure.Payments;
using FoodCommerce.Infrastructure.Email;
using FoodCommerce.Infrastructure.Orders;
using FoodCommerce.Infrastructure.Persistence;
using FoodCommerce.Infrastructure.Security;
using FoodCommerce.Infrastructure.Shopping;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FoodCommerce.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("FoodCommerce")
            ?? throw new InvalidOperationException("Connection string 'FoodCommerce' is not configured.");

        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsHistoryTable("__EFMigrationsHistory", Schemas.Platform);
                sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null);
                sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery);
            });
            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
            if (environment.IsDevelopment())
            {
                options.EnableDetailedErrors();
            }
        });
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .PostConfigure(o =>
            {
                if (string.IsNullOrWhiteSpace(o.SigningKey) && environment.IsDevelopment())
                {
                    // Ephemeral dev key: sessions do not survive restarts, which is acceptable locally.
                    o.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
                }
            })
            .Validate(o => !string.IsNullOrWhiteSpace(o.SigningKey), "Jwt:SigningKey must be configured (use user-secrets or an environment variable).")
            .Validate(o => o.AccessTokenLifetime > TimeSpan.Zero && o.AccessTokenLifetime <= TimeSpan.FromHours(1), "Jwt:AccessTokenLifetime must be between 0 and 1 hour.")
            .ValidateOnStart();

        services.AddOptions<PasswordHashingOptions>()
            .Bind(configuration.GetSection(PasswordHashingOptions.SectionName))
            .Validate(o => o.Iterations >= 10_000, "PasswordHashing:Iterations is too low.")
            .ValidateOnStart();

        services.AddSingleton<Application.Common.IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ISecureTokenService, SecureTokenService>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        var logEmailLinks = environment.IsDevelopment();
        services.AddSingleton<IEmailSender>(sp =>
            new LoggingEmailSender(sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<LoggingEmailSender>>(), logEmailLinks));
        services.AddMemoryCache();
        services.AddScoped<DatabaseInitializer>();
        services.AddScoped<CatalogSeeder>();
        services.AddScoped<ICatalogQueries, CatalogQueries>();
        services.AddScoped<CatalogCacheInvalidator>();
        services.AddScoped<IAdminCatalogService, AdminCatalogService>();
        services.AddScoped<IOutboxDispatcher, OutboxDispatcher>();
        services.AddOptions<CommerceCartOptions>().Bind(configuration.GetSection(CommerceCartOptions.SectionName));
        services.AddScoped<ICartService, CartService>();

        services.AddOptions<RazorpayOptions>()
            .Bind(configuration.GetSection(RazorpayOptions.SectionName))
            .PostConfigure(o =>
            {
                if (string.IsNullOrWhiteSpace(o.KeyId))
                {
                    o.KeyId = "rzp_test_jaadi_simulated";
                }

                if (string.IsNullOrWhiteSpace(o.KeySecret) && (environment.IsDevelopment() || environment.EnvironmentName == "Testing"))
                {
                    o.KeySecret = "jaadi_simulated_secret";
                    o.WebhookSecret = "jaadi_simulated_webhook_secret";
                    o.Mode = "Simulated";
                }
            })
            .ValidateOnStart();

        services.AddHttpClient<HttpRazorpayClient>();
        services.AddSingleton<SimulatedRazorpayClient>();
        services.AddSingleton<IRazorpayClient>(sp =>
        {
            var mode = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<RazorpayOptions>>().Value;
            return mode.IsSimulated ? sp.GetRequiredService<SimulatedRazorpayClient>() : sp.GetRequiredService<HttpRazorpayClient>();
        });

        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<PaymentCaptureProcessor>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IOrderService, OrderService>();

        return services;
    }
}
