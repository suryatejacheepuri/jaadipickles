using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FoodCommerce.Application.Payments;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.Payments;

internal sealed class HttpRazorpayClient(
    HttpClient http,
    IOptions<RazorpayOptions> options,
    ILogger<HttpRazorpayClient> logger) : IRazorpayClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly RazorpayOptions _options = options.Value;

    public string KeyId => _options.KeyId;

    public string CheckoutMode => string.Equals(_options.Mode, "Live", StringComparison.OrdinalIgnoreCase) ? "Live" : "Test";

    public async Task<RazorpayOrderResponse> CreateOrderAsync(RazorpayOrderRequest request, CancellationToken cancellationToken)
    {
        var payload = new
        {
            amount = request.AmountPaise,
            currency = request.Currency,
            receipt = request.Receipt,
            notes = request.NotesOrderId is null ? null : new { orderId = request.NotesOrderId },
        };
        using var response = await PostAsync("/orders", payload, cancellationToken);
        var doc = await response.Content.ReadFromJsonAsync<JsonElement>(Json, cancellationToken);
        if (doc.ValueKind == JsonValueKind.Undefined || doc.ValueKind == JsonValueKind.Null)
        {
            throw new InvalidOperationException("Empty Razorpay order response.");
        }
        return new RazorpayOrderResponse(
            doc.GetProperty("id").GetString()!,
            doc.GetProperty("amount").GetInt32(),
            doc.GetProperty("currency").GetString()!,
            doc.GetProperty("status").GetString() ?? "created");
    }

    public async Task<RazorpayRefundResponse> CreateRefundAsync(RazorpayRefundRequest request, CancellationToken cancellationToken)
    {
        var payload = new
        {
            amount = request.AmountPaise,
            notes = request.Notes is null ? null : new { reason = request.Notes },
        };
        using var response = await PostAsync($"/payments/{request.PaymentId}/refund", payload, cancellationToken);
        var doc = await response.Content.ReadFromJsonAsync<JsonElement>(Json, cancellationToken);
        return new RazorpayRefundResponse(
            doc.GetProperty("id").GetString()!,
            doc.GetProperty("status").GetString() ?? "processed");
    }

    public string CreateSimulatedPaymentId(string razorpayOrderId) =>
        throw new InvalidOperationException("Simulated payment ids are not used with the HTTP Razorpay client.");

    private async Task<HttpResponseMessage> PostAsync(string path, object payload, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload, Json);
        using var message = new HttpRequestMessage(HttpMethod.Post, $"{_options.ApiBaseUrl.TrimEnd('/')}{path}")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.KeyId}:{_options.KeySecret}"));
        message.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        var response = await http.SendAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogWarning("Razorpay API {Path} failed with {Status}: {Body}", path, response.StatusCode, body);
            response.EnsureSuccessStatusCode();
        }

        return response;
    }
}