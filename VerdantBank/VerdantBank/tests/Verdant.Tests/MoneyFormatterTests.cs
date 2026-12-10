using Verdant.Contracts;

namespace Verdant.Tests;

public class MoneyFormatterTests
{
    [Theory]
    [InlineData(0, "0,00\u00A0€")]
    [InlineData(5, "0,05\u00A0€")]
    [InlineData(100, "1,00\u00A0€")]
    [InlineData(123_456, "1\u00A0234,56\u00A0€")]
    [InlineData(100_000_000, "1\u00A0000\u00A0000,00\u00A0€")]
    [InlineData(-5, "\u22120,05\u00A0€")]
    public void Format_uses_bulgarian_grouping_and_euro_symbol(long minor, string expected)
    {
        Assert.Equal(expected, MoneyFormatter.Format(minor));
    }

    [Theory]
    [InlineData("12.50", 1_250)]
    [InlineData("12,5", 1_250)]
    [InlineData("1 200", 120_000)]
    [InlineData("0.01", 1)]
    [InlineData("  7 ", 700)]
    public void TryParseMinor_accepts_valid_amounts(string input, long expected)
    {
        Assert.True(MoneyFormatter.TryParseMinor(input, out var minor));
        Assert.Equal(expected, minor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1.234")]
    [InlineData("99999999999999999999999")]
    public void TryParseMinor_rejects_invalid_amounts(string? input)
    {
        Assert.False(MoneyFormatter.TryParseMinor(input, out _));
    }
}
