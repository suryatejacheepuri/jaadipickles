using System.Globalization;
using System.Text;

namespace FoodCommerce.Application.Catalog;

/// <summary>
/// Opaque product-list cursor. Payload is base64 of <c>{productId}|{publishedAtUtcTicks}</c>
/// with an optional third segment for sort key (price or name) when not sorting by newest.
/// </summary>
public static class ProductListCursor
{
    public static string Encode(Guid productId, DateTimeOffset publishedAtUtc, string? sortKey = null)
    {
        var payload = sortKey is null
            ? $"{productId:D}|{publishedAtUtc.UtcTicks}"
            : $"{productId:D}|{publishedAtUtc.UtcTicks}|{sortKey}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload));
    }

    public static bool TryDecode(string? cursor, out Guid productId, out DateTimeOffset publishedAtUtc, out string? sortKey)
    {
        productId = default;
        publishedAtUtc = default;
        sortKey = null;

        if (string.IsNullOrWhiteSpace(cursor))
        {
            return false;
        }

        try
        {
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(cursor.Trim()));
            var parts = decoded.Split('|', 3);
            if (parts.Length < 2
                || !Guid.TryParse(parts[0], out productId)
                || !long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks))
            {
                return false;
            }

            publishedAtUtc = new DateTimeOffset(ticks, TimeSpan.Zero);
            if (parts.Length == 3)
            {
                sortKey = parts[2];
            }

            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}