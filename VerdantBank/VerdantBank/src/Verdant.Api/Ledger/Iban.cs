namespace Verdant.Api.Ledger;

/// <summary>Generates structurally valid Bulgarian-format IBANs (22 chars) for the fictional bank code VRDN.</summary>
public static class Iban
{
    public static string Generate(int sequence)
    {
        var bban = $"VRDN920010{sequence:D8}";
        var rearranged = bban + "BG00";
        var check = 98 - Mod97(rearranged);
        return $"BG{check:D2}{bban}";
    }

    public static bool IsValid(string? iban)
    {
        if (string.IsNullOrWhiteSpace(iban))
        {
            return false;
        }

        var compact = iban.Replace(" ", "").ToUpperInvariant();
        if (compact.Length != 22 || !compact.StartsWith("BG", StringComparison.Ordinal))
        {
            return false;
        }

        return Mod97(compact[4..] + compact[..4]) == 1;
    }

    private static int Mod97(string text)
    {
        var remainder = 0;
        foreach (var c in text)
        {
            if (char.IsDigit(c))
            {
                remainder = (remainder * 10 + (c - '0')) % 97;
            }
            else if (c is >= 'A' and <= 'Z')
            {
                remainder = (remainder * 100 + (c - 'A' + 10)) % 97;
            }
            else
            {
                return -1;
            }
        }

        return remainder;
    }
}
