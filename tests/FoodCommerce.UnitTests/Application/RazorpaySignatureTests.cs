using FoodCommerce.Application.Payments;

namespace FoodCommerce.UnitTests.Application;

public sealed class RazorpaySignatureTests
{
    private const string Secret = "jaadi_simulated_secret";

    [Fact]
    public void Checkout_signature_roundtrip()
    {
        var orderId = "order_test123";
        var paymentId = "pay_test456";
        var signature = RazorpaySignatures.SignCheckout(orderId, paymentId, Secret);
        Assert.True(RazorpaySignatures.VerifyCheckout(orderId, paymentId, signature, Secret));
        Assert.False(RazorpaySignatures.VerifyCheckout(orderId, paymentId, "deadbeef", Secret));
    }

    [Fact]
    public void Webhook_signature_roundtrip()
    {
        const string body = """{"event":"payment.captured","id":"evt_1"}""";
        var signature = RazorpaySignatures.SignWebhook(body, "webhook_secret");
        Assert.True(RazorpaySignatures.VerifyWebhook(body, signature, "webhook_secret"));
    }
}