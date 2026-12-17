using FoodCommerce.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FoodCommerce.Api.Infrastructure;

public static class HttpContextExtensions
{
    public const string CorrelationIdHeader = "X-Correlation-ID";

    public static ClientContext ToClientContext(this HttpContext context) =>
        new(
            context.Connection.RemoteIpAddress?.ToString(),
            context.Request.Headers.UserAgent.ToString() is { Length: > 0 } ua ? ua : null,
            context.TraceIdentifier);
}

/// <summary>Maps application <see cref="Error"/>s to RFC 9457 problem responses.</summary>
public static class ErrorResults
{
    public static IActionResult ToProblem(this ControllerBase controller, Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Locked => StatusCodes.Status423Locked,
            _ => StatusCodes.Status500InternalServerError,
        };

        ProblemDetails problem = error.FieldErrors is { Count: > 0 } fields
            ? new ValidationProblemDetails(fields.ToDictionary(k => k.Key, v => v.Value)) { Title = error.Message }
            : new ProblemDetails { Title = error.Message };
        problem.Status = status;
        problem.Extensions["code"] = error.Code;
        problem.Extensions["traceId"] = controller.HttpContext.TraceIdentifier;

        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
}

/// <summary>
/// Requires a custom header on cookie-authenticated endpoints. Browsers cannot send custom headers
/// cross-site without a CORS preflight, so together with SameSite=Strict this blocks CSRF.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireCsrfHeaderAttribute : Attribute, IAuthorizationFilter
{
    public const string HeaderName = "X-Requested-With";
    public const string ExpectedValue = "JaadiPickles";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (!string.Equals(context.HttpContext.Request.Headers[HeaderName], ExpectedValue, StringComparison.Ordinal))
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Missing anti-forgery header.",
                Extensions = { ["code"] = "security.csrf_header_missing" },
            })
            { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}
