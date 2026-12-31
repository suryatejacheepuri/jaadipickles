using Serilog.Context;

namespace FoodCommerce.Api.Infrastructure;

/// <summary>Baseline security headers for a JSON API, plus correlation-id propagation into logs.</summary>
internal sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    private static bool IsPublicCatalogMediaRequest(PathString path) =>
        path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase, out var remainder)
        && remainder.StartsWithSegments("/v1/storefront/catalog-media", StringComparison.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(HttpContextExtensions.CorrelationIdHeader, out var incoming)
            && incoming.ToString() is { Length: > 0 and <= 64 } id
            && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or ':' or '.'))
        {
            context.TraceIdentifier = id;
        }

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            // Public catalog blobs are embedded from SWA (different site than App Service).
            if (IsPublicCatalogMediaRequest(context.Request.Path))
            {
                headers["Cross-Origin-Resource-Policy"] = "cross-origin";
            }
            else
            {
                headers["Cross-Origin-Resource-Policy"] = "same-site";
            }
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
            headers[HttpContextExtensions.CorrelationIdHeader] = context.TraceIdentifier;
            if (context.Request.Path.StartsWithSegments("/api/v1/auth", StringComparison.OrdinalIgnoreCase)
                || context.Request.Path.StartsWithSegments("/api/v1/account", StringComparison.OrdinalIgnoreCase))
            {
                headers.CacheControl = "no-store";
                headers.Pragma = "no-cache";
            }

            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", context.TraceIdentifier))
        {
            await next(context);
        }
    }
}
