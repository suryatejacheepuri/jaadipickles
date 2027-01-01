namespace FoodCommerce.Api.Admin;

internal static class AdminDashboardDateRange
{
    internal sealed record Resolved(DateOnly From, DateOnly To, string? Error = null);

    internal static Resolved Resolve(string? from, string? to, DateOnly utcToday)
    {
        var monthStart = new DateOnly(utcToday.Year, utcToday.Month, 1);

        if (!TryParseQuery(from, out var fromDate, out var fromError))
        {
            return new Resolved(monthStart, utcToday, fromError);
        }

        if (!TryParseQuery(to, out var toDate, out var toError))
        {
            return new Resolved(monthStart, utcToday, toError);
        }

        var fromResolved = fromDate ?? monthStart;
        var toResolved = toDate ?? utcToday;
        if (toResolved < fromResolved)
        {
            toResolved = fromResolved;
        }

        if (toResolved > fromResolved.AddYears(1))
        {
            return new Resolved(fromResolved, toResolved, "Date range cannot exceed one year.");
        }

        return new Resolved(fromResolved, toResolved);
    }

    private static bool TryParseQuery(string? value, out DateOnly? parsed, out string? error)
    {
        parsed = null;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (DateOnly.TryParse(value, out var date))
        {
            parsed = date;
            return true;
        }

        error = "Invalid date. Use yyyy-MM-dd.";
        return false;
    }
}