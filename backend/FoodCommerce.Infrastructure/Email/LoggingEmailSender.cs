using FoodCommerce.Application.Common;
using Microsoft.Extensions.Logging;

namespace FoodCommerce.Infrastructure.Email;

/// <summary>
/// Fallback sender used until a real provider is configured (see docs/deployment/DEPLOYMENT_GUIDE.md).
/// In Development it logs the full link so flows can be exercised locally. Everywhere else the link
/// is redacted, because verification and reset links are bearer credentials and must never reach logs.
/// </summary>
internal sealed partial class LoggingEmailSender(ILogger<LoggingEmailSender> logger, bool includeLinks) : IEmailSender
{
    public Task SendEmailVerificationAsync(string toEmail, string fullName, Uri verificationLink, CancellationToken cancellationToken)
    {
        Log("Verify your email", toEmail, verificationLink);
        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(string toEmail, string fullName, Uri resetLink, CancellationToken cancellationToken)
    {
        Log("Reset your password", toEmail, resetLink);
        return Task.CompletedTask;
    }

    private void Log(string subject, string to, Uri link)
    {
        if (includeLinks)
        {
            LogDevEmail(logger, subject, to, link);
        }
        else
        {
            LogUndelivered(logger, subject, to);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "[DEV EMAIL] {Subject} -> {To}: {Link}")]
    private static partial void LogDevEmail(ILogger logger, string subject, string to, Uri link);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Email '{Subject}' to {To} was not delivered: no email provider is configured.")]
    private static partial void LogUndelivered(ILogger logger, string subject, string to);
}
