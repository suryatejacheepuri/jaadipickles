using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace FoodCommerce.Application.Catalog;

public static partial class CatalogSlug
{
    public static string Normalize(string slug) => slug.Trim().ToLowerInvariant();

    public static string FromName(string name)
    {
        var normalized = name.Trim().ToLowerInvariant();
        var buffer = new StringBuilder(normalized.Length);
        var lastWasDash = false;
        foreach (var ch in normalized)
        {
            if (char.IsLetterOrDigit(ch))
            {
                buffer.Append(ch);
                lastWasDash = false;
            }
            else if (!lastWasDash)
            {
                buffer.Append('-');
                lastWasDash = true;
            }
        }

        var slug = buffer.ToString().Trim('-');
        return slug.Length == 0 ? "item" : SlugSanitizer().Replace(slug, string.Empty);
    }

    [GeneratedRegex("-{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex SlugSanitizer();
}