using FoodCommerce.Application.Common;
using Microsoft.Extensions.Logging;

namespace FoodCommerce.Infrastructure.Email;

/// <summary>
/// Development-only sender that writes emails to the log instead of delivering them. Production must
/// register a real provider (see docs/deployment/DEPLOYMENT_GUIDE.md); the API logs a startup warning otherwise.
/// </summary>
internal sealed partial class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendEmailVerificationAsync(string toEmail, string fullName, Uri verificationLink, CancellationToken cancellationToken)
    {
        LogEmail(logger, "Verify your email", toEmail, verificationLink);
        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(string toEmail, string fullName, Uri resetLink, CancellationToken cancellationToken)
    {
        LogEmail(logger, "Reset your password", toEmail, resetLink);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "[DEV EMAIL] {Subject} -> {To}: {Link}")]
    private static partial void LogEmail(ILogger logger, string subject, string to, Uri link);
}
