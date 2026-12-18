using FoodCommerce.Application.Payments;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.Payments;

internal sealed class SimulatedRazorpayClient(IOptions<RazorpayOptions> options) : IRazorpayClient
{
    private readonly RazorpayOptions _options = options.Value;

    public string KeyId => _options.KeyId;

    public string CheckoutMode => "Simulated";

    public Task<RazorpayOrderResponse> CreateOrderAsync(RazorpayOrderRequest request, CancellationToken cancellationToken)
    {
        var id = $"order_{Guid.NewGuid():N}"[..20];
        return Task.FromResult(new RazorpayOrderResponse(id, request.AmountPaise, request.Currency, "created"));
    }

    public Task<RazorpayRefundResponse> CreateRefundAsync(RazorpayRefundRequest request, CancellationToken cancellationToken)
    {
        var id = $"rfnd_{Guid.NewGuid():N}"[..20];
        return Task.FromResult(new RazorpayRefundResponse(id, "processed"));
    }

    public string CreateSimulatedPaymentId(string razorpayOrderId) =>
        $"pay_{Guid.NewGuid():N}"[..20];
}