namespace FoodCommerce.Application.Payments;

public sealed class RazorpayOptions
{
    public const string SectionName = "Razorpay";

    /// <summary><c>Simulated</c> (local/CI without network), <c>Test</c> or <c>Live</c> for the HTTP client.</summary>
    public string Mode { get; set; } = "Simulated";

    public string KeyId { get; set; } = "rzp_test_jaadi_simulated";

    public string KeySecret { get; set; } = "jaadi_simulated_secret";

    public string WebhookSecret { get; set; } = "jaadi_simulated_webhook_secret";

    public string ApiBaseUrl { get; set; } = "https://api.razorpay.com/v1";

    public bool IsSimulated => string.Equals(Mode, "Simulated", StringComparison.OrdinalIgnoreCase);
}