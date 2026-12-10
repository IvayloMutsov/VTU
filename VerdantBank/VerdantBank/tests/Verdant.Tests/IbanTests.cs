using Verdant.Api.Ledger;

namespace Verdant.Tests;

public class IbanTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(42)]
    [InlineData(99_999_999)]
    public void Generated_ibans_are_22_characters_and_pass_the_mod97_check(int sequence)
    {
        var iban = Iban.Generate(sequence);

        Assert.Equal(22, iban.Length);
        Assert.StartsWith("BG", iban);
        Assert.True(Iban.IsValid(iban));
    }

    [Fact]
    public void A_single_changed_digit_fails_validation()
    {
        var iban = Iban.Generate(7);
        var tampered = iban[..^1] + (iban[^1] == '0' ? '1' : '0');

        Assert.False(Iban.IsValid(tampered));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("BG00")]
    [InlineData("DE89370400440532013000")]
    public void Malformed_ibans_are_invalid(string? value)
    {
        Assert.False(Iban.IsValid(value));
    }
}
