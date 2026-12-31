using Asp.Versioning;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Api.Realtime;
using FoodCommerce.Application.Catalog;
using FoodCommerce.Application.Commerce;
using FoodCommerce.Application;
using FoodCommerce.Application.Auth;
using FoodCommerce.Infrastructure;
using FoodCommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using System.Text.Json.Serialization;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddOptions<AuthOptions>()
    .Bind(builder.Configuration.GetSection(AuthOptions.SectionName))
    .Validate(o => o.MaxFailedSignInAttempts > 0 && o.LockoutDuration > TimeSpan.Zero, "Auth lockout settings are invalid.")
    .Validate(o => o.RefreshTokenLifetime <= o.RefreshTokenFamilyLifetime, "Auth:RefreshTokenLifetime must not exceed the family lifetime.")
    .ValidateOnStart();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration, builder.Environment)
    .AddApiAuthentication(builder.Configuration)
    .AddApiRateLimiting(builder.Configuration);

builder.Services.AddSignalR();
builder.Services.AddOptions<GuestCartCookieOptions>().Bind(builder.Configuration.GetSection(GuestCartCookieOptions.SectionName));
builder.Services.AddSingleton<GuestCartCookie>();
builder.Services.AddOptions<CommerceCartOptions>()
    .Bind(builder.Configuration.GetSection(CommerceCartOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddScoped<ICatalogRealtimeNotifier, SignalRCommerceRealtimeNotifier>();
builder.Services.AddScoped<ICommerceRealtimeNotifier>(sp => sp.GetRequiredService<ICatalogRealtimeNotifier>());

builder.Services
    // Field validation is owned by the application layer (FluentValidation) so the rules live in one place.
    .AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = false;
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddMvc()
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    })
    .AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddResponseCaching();
}

builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>("database", tags: ["ready"]);

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length > 0)
{
    // Cross-origin SWA → App Service: credentialed fetches need SameSite=None (guest cart + auth refresh).
    builder.Services.PostConfigure<GuestCartCookieOptions>(o => o.SameSite = "None");
    builder.Services.PostConfigure<RefreshCookieOptions>(o => o.SameSite = "None");
}

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowCredentials()
    .WithHeaders(
        "Content-Type",
        "Authorization",
        RequireCsrfHeaderAttribute.HeaderName,
        GuestCartHeader.Name,
        FoodCommerce.Api.Infrastructure.HttpContextExtensions.CorrelationIdHeader)
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .SetPreflightMaxAge(TimeSpan.FromHours(1))));

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    foreach (var proxy in builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
    {
        options.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
    }
});

var app = builder.Build();

if (!app.Environment.IsDevelopment() && app.Configuration["Email:Provider"] is null or "Log")
{
    app.Logger.LogWarning("No email provider configured: verification and password-reset emails will only be logged.");
}

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
}

app.UseForwardedHeaders();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Auth responses carry tokens; skip compression there to rule out BREACH-style attacks.
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api/v1/auth", StringComparison.OrdinalIgnoreCase),
    branch => branch.UseResponseCompression());

app.UseCors();
if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseResponseCaching();
}

app.UseMiddleware<SqlRateLimitScopeMiddleware>();
app.UseMiddleware<LoginEmailRateLimitMiddleware>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().WithDocumentPerVersion().AllowAnonymous();
}

app.MapControllers();
app.MapHub<CommerceHub>(CommerceHub.HubPath);
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous().DisableRateLimiting();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous().DisableRateLimiting();

await app.RunAsync();

/// <summary>Entry point; public so integration tests can host the API in-memory.</summary>
public partial class Program;
