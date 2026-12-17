using FoodCommerce.Infrastructure.Email;
using Microsoft.Extensions.Logging;

namespace FoodCommerce.UnitTests.Infrastructure;

public sealed class LoggingEmailSenderTests
{
    private static readonly Uri ResetLink = new("https://www.jaadipickles.com/auth/reset-password?token=secret-token-value");

    [Fact]
    public async Task Outside_development_links_are_never_written_to_logs()
    {
        var logger = new CapturingLogger();
        var sender = new LoggingEmailSender(logger, includeLinks: false);

        await sender.SendPasswordResetAsync("asha@example.com", "Asha", ResetLink, CancellationToken.None);
        await sender.SendEmailVerificationAsync("asha@example.com", "Asha", ResetLink, CancellationToken.None);

        Assert.Equal(2, logger.Messages.Count);
        Assert.All(logger.Messages, m => Assert.DoesNotContain("secret-token-value", m, StringComparison.Ordinal));
        Assert.All(logger.Levels, l => Assert.Equal(LogLevel.Warning, l));
    }

    [Fact]
    public async Task In_development_the_link_is_logged_for_local_testing()
    {
        var logger = new CapturingLogger();
        var sender = new LoggingEmailSender(logger, includeLinks: true);

        await sender.SendPasswordResetAsync("asha@example.com", "Asha", ResetLink, CancellationToken.None);

        Assert.Contains("secret-token-value", Assert.Single(logger.Messages), StringComparison.Ordinal);
    }

    private sealed class CapturingLogger : ILogger<LoggingEmailSender>
    {
        public List<string> Messages { get; } = [];

        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Levels.Add(logLevel);
            Messages.Add(formatter(state, exception));
        }
    }
}
