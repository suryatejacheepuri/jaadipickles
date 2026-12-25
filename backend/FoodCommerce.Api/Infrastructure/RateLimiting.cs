using System.Globalization;
using System.Threading.RateLimiting;
using FoodCommerce.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FoodCommerce.Api.Infrastructure;

public static class RateLimitPolicies
{
    public const string AuthLogin = "auth-login";
    public const string AuthRegister = "auth-register";
    public const string AuthRefresh = "auth-refresh";
    public const string AuthSensitive = "auth-sensitive";
}

public sealed class RateLimitRule
{
    public int PermitLimit { get; set; }

    public TimeSpan Window { get; set; }
}

/// <summary>Per-client-IP fixed-window limits. Values are configurable under <c>RateLimiting</c>.</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>When true, auth rate limits are stored in SQL Server so they apply across API instances.</summary>
    public bool UseSqlServerStore { get; set; }

    public RateLimitRule Global { get; set; } = new() { PermitLimit = 600, Window = TimeSpan.FromMinutes(1) };

    public RateLimitRule Login { get; set; } = new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) };

    /// <summary>Sign-in attempts allowed per normalised email across the cluster (see login middleware).</summary>
    public RateLimitRule LoginPerEmail { get; set; } = new() { PermitLimit = 20, Window = TimeSpan.FromMinutes(15) };

    public RateLimitRule Register { get; set; } = new() { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) };

    public RateLimitRule Refresh { get; set; } = new() { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) };

    public RateLimitRule Sensitive { get; set; } = new() { PermitLimit = 5, Window = TimeSpan.FromMinutes(15) };
}

public static class RateLimitingSetup
{
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(RateLimitingOptions.SectionName).Get<RateLimitingOptions>() ?? new RateLimitingOptions();
        services.Configure<RateLimitingOptions>(configuration.GetSection(RateLimitingOptions.SectionName));

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                FixedWindow(ClientKey(ctx), options.Global, options, isAuthPolicy: false));

            limiter.AddPolicy(RateLimitPolicies.AuthLogin, ctx => FixedWindow(ClientKey(ctx), options.Login, options, isAuthPolicy: true));
            limiter.AddPolicy(RateLimitPolicies.AuthRegister, ctx => FixedWindow(ClientKey(ctx), options.Register, options, isAuthPolicy: true));
            limiter.AddPolicy(RateLimitPolicies.AuthRefresh, ctx => FixedWindow(ClientKey(ctx), options.Refresh, options, isAuthPolicy: true));
            limiter.AddPolicy(RateLimitPolicies.AuthSensitive, ctx => FixedWindow(ClientKey(ctx), options.Sensitive, options, isAuthPolicy: true));

            limiter.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                context.HttpContext.Response.ContentType = "application/problem+json";
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too many requests. Please wait a moment and try again.",
                        Extensions = { ["code"] = "rate_limited", ["traceId"] = context.HttpContext.TraceIdentifier },
                    },
                    options: null,
                    contentType: "application/problem+json",
                    cancellationToken: cancellationToken);
            };
        });

        return services;
    }

    private static string ClientKey(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static RateLimitPartition<string> FixedWindow(string key, RateLimitRule rule, RateLimitingOptions options, bool isAuthPolicy) =>
        options.UseSqlServerStore && isAuthPolicy
            ? RateLimitPartition.Get($"sql:{key}", _ => new SqlFixedWindowRateLimiter($"rl:{key}", rule))
            : RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rule.PermitLimit,
                Window = rule.Window,
                QueueLimit = 0,
                AutoReplenishment = true,
            });

    private sealed class SqlFixedWindowRateLimiter(string partitionKey, RateLimitRule rule) : RateLimiter
    {
        private readonly RateLimitRule _rule = rule;
        private readonly string _partitionKey = partitionKey;

        protected override RateLimitLease AttemptAcquireCore(int permitCount)
        {
            var store = HttpContextRateLimitServices.Store;
            if (store is null)
            {
                return new SqlLease(permitCount, succeeded: true);
            }

            var remaining = store.TryAcquireAsync(
                _partitionKey,
                permitCount,
                _rule.PermitLimit,
                _rule.Window,
                CancellationToken.None).GetAwaiter().GetResult();
            return new SqlLease(permitCount, remaining >= 0);
        }

        protected override ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
        {
            var store = HttpContextRateLimitServices.Store;
            if (store is null)
            {
                return ValueTask.FromResult<RateLimitLease>(new SqlLease(permitCount, succeeded: true));
            }

            return AcquireSlowAsync(permitCount, cancellationToken);
        }

        private async ValueTask<RateLimitLease> AcquireSlowAsync(int permitCount, CancellationToken cancellationToken)
        {
            var remaining = await HttpContextRateLimitServices.Store!.TryAcquireAsync(
                _partitionKey,
                permitCount,
                _rule.PermitLimit,
                _rule.Window,
                cancellationToken);
            return new SqlLease(permitCount, remaining >= 0);
        }

        public override TimeSpan? IdleDuration => null;

        public override RateLimiterStatistics? GetStatistics() => null;

        private sealed class SqlLease(int permitCount, bool succeeded) : RateLimitLease
        {
            public override bool IsAcquired => succeeded;

            public override IEnumerable<string> MetadataNames => [];

            public override bool TryGetMetadata(string metadataName, out object? metadata)
            {
                metadata = null;
                return false;
            }
        }
    }
}

/// <summary>Scoped per-request access to SQL rate limit store from synchronous rate limiter callbacks.</summary>
internal static class HttpContextRateLimitServices
{
    private static readonly AsyncLocal<IRateLimitCounterStore?> Current = new();

    public static IRateLimitCounterStore? Store => Current.Value;

    public static void Bind(IRateLimitCounterStore store) => Current.Value = store;

    public static void Clear() => Current.Value = null;
}

internal sealed class SqlRateLimitScopeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IRateLimitCounterStore store)
    {
        HttpContextRateLimitServices.Bind(store);
        try
        {
            await next(context);
        }
        finally
        {
            HttpContextRateLimitServices.Clear();
        }
    }
}
