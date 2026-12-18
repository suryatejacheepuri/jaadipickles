using System.Globalization;
using System.Text.Json;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Api.Infrastructure;

/// <summary>Applies a distributed per-email limit to sign-in attempts, complementing the per-IP limiter.</summary>
public sealed class LoginEmailRateLimitMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IRateLimitCounterStore store, IOptions<RateLimitingOptions> options, TimeProvider timeProvider)
    {
        if (!HttpMethods.IsPost(context.Request.Method)
            || !context.Request.Path.StartsWithSegments("/api/v1/auth/login", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        var settings = options.Value;
        if (!settings.UseSqlServerStore || settings.LoginPerEmail is not { PermitLimit: > 0 } emailRule)
        {
            await next(context);
            return;
        }

        context.Request.EnableBuffering();
        string? normalizedEmail = null;
        try
        {
            using var doc = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
            if (doc.RootElement.TryGetProperty("email", out var emailProp))
            {
                normalizedEmail = User.NormalizeEmail(emailProp.GetString() ?? string.Empty);
            }
        }
        catch (JsonException)
        {
            await next(context);
            return;
        }
        finally
        {
            context.Request.Body.Position = 0;
        }

        if (string.IsNullOrEmpty(normalizedEmail))
        {
            await next(context);
            return;
        }

        var partition = $"login-email:{normalizedEmail}";
        var remaining = await store.TryAcquireAsync(
            partition,
            permitCount: 1,
            emailRule.PermitLimit,
            emailRule.Window,
            context.RequestAborted);

        if (remaining >= 0)
        {
            await next(context);
            return;
        }

        var retryAfter = (int)Math.Ceiling(emailRule.Window.TotalSeconds);
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.Headers.RetryAfter = retryAfter.ToString(CultureInfo.InvariantCulture);
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many sign-in attempts for this account. Please wait a moment and try again.",
                Extensions = { ["code"] = "rate_limited", ["traceId"] = context.TraceIdentifier },
            });
    }
}