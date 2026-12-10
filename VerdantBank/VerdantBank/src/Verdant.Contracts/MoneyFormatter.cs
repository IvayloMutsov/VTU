using System.Globalization;
using System.Text;

namespace Verdant.Contracts;

public static class MoneyFormatter
{
    /// <summary>Formats minor units the Bulgarian way: 1 234,56 €</summary>
    public static string Format(long minor, string currency = "EUR")
    {
        var negative = minor < 0;
        var abs = negative ? -(decimal)minor : minor;
        var whole = (long)(abs / 100m);
        var cents = (int)(abs % 100m);

        var digits = whole.ToString(CultureInfo.InvariantCulture);
        var grouped = new StringBuilder();
        for (var i = 0; i < digits.Length; i++)
        {
            if (i > 0 && (digits.Length - i) % 3 == 0)
            {
                grouped.Append('\u00A0');
            }
            grouped.Append(digits[i]);
        }

        var sign = negative ? "\u2212" : "";
        return $"{sign}{grouped},{cents:D2}\u00A0{Symbol(currency)}";
    }

    /// <summary>Parses user input such as "12.50", "12,5" or "1 200" into minor units. Rejects zero, negatives and more than two decimals.</summary>
    public static bool TryParseMinor(string? input, out long minor)
    {
        minor = 0;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var cleaned = input.Trim().Replace(" ", "").Replace("\u00A0", "").Replace(',', '.');
        if (!decimal.TryParse(cleaned, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        if (value <= 0)
        {
            return false;
        }

        var scaled = value * 100m;
        if (scaled != decimal.Truncate(scaled) || scaled > long.MaxValue)
        {
            return false;
        }

        minor = (long)scaled;
        return true;
    }

    private static string Symbol(string currency) =>
        string.Equals(currency, "EUR", StringComparison.OrdinalIgnoreCase) ? "€" : currency;
}
