using System.Security.Cryptography;
using System.Text;

namespace FoodCommerce.Application.Payments;

public static class RazorpaySignatures
{
    public static bool VerifyCheckout(string orderId, string paymentId, string signature, string keySecret)
    {
        var expected = ComputeHmac($"{orderId}|{paymentId}", keySecret);
        return FixedTimeEquals(expected, signature);
    }

    public static bool VerifyWebhook(string rawBody, string signature, string webhookSecret)
    {
        var expected = ComputeHmac(rawBody, webhookSecret);
        return FixedTimeEquals(expected, signature);
    }

    public static string SignCheckout(string orderId, string paymentId, string keySecret) =>
        ComputeHmac($"{orderId}|{paymentId}", keySecret);

    public static string SignWebhook(string rawBody, string webhookSecret) =>
        ComputeHmac(rawBody, webhookSecret);

    private static string ComputeHmac(string payload, string secret)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var data = Encoding.UTF8.GetBytes(payload);
        var hash = HMACSHA256.HashData(key, data);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static bool FixedTimeEquals(string expectedHex, string actualHex)
    {
        if (string.IsNullOrEmpty(expectedHex) || string.IsNullOrEmpty(actualHex))
        {
            return false;
        }

        try
        {
            var expected = Convert.FromHexString(expectedHex);
            var actual = Convert.FromHexString(actualHex);
            return expected.Length == actual.Length && CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}