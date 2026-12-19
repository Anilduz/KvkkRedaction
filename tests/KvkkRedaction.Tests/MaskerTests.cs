using KvkkRedaction.Masking;
using KvkkRedaction.Testing;

namespace KvkkRedaction.Tests;

public class MaskerTests
{
    private readonly FakeTurkishData _fake = new(1234);

    [Fact]
    public void Tckn_keeps_first_three_and_last_two()
    {
        var tckn = _fake.Tckn();
        Assert.Equal($"{tckn[..3]}******{tckn[9..]}", TurkishPiiMasker.MaskTckn(tckn));
    }

    [Fact]
    public void Vkn_keeps_first_two_and_last_two()
    {
        var vkn = _fake.Vkn();
        Assert.Equal($"{vkn[..2]}******{vkn[8..]}", TurkishPiiMasker.MaskVkn(vkn));
    }

    [Fact]
    public void Iban_keeps_country_check_digits_and_last_four()
    {
        var iban = _fake.Iban();
        var expected = $"{iban[..4]} **** **** **** **** **{iban[22..24]} {iban[24..]}";
        Assert.Equal(expected, TurkishPiiMasker.MaskIban(iban));
        Assert.Equal(expected, TurkishPiiMasker.MaskIban(Validation.TrIban.Format(iban)!));
    }

    [Theory]
    [InlineData("0532 000 00 34")]
    [InlineData("+905320000034")]
    [InlineData("5320000034")]
    public void Phone_keeps_first_digit_and_last_two(string phone) =>
        Assert.Equal("+90 5** *** ** 34", TurkishPiiMasker.MaskPhone(phone));

    [Theory]
    [InlineData("ayse.kaya@example.com", "a***@example.com")]
    [InlineData("x@example.org", "x***@example.org")]
    public void Email_keeps_first_char_and_domain(string email, string expected) =>
        Assert.Equal(expected, TurkishPiiMasker.MaskEmail(email));

    [Fact]
    public void Plate_keeps_province_code() =>
        Assert.Equal("34 *** ***", TurkishPiiMasker.MaskPlate("34 ABC 123"));

    [Fact]
    public void Person_name_keeps_initials() =>
        Assert.Equal("D***** K*****-Ö****", TurkishPiiMasker.MaskPersonName("Deneme Kişisi-Örnek"));

    [Theory]
    [InlineData(TurkishPiiKind.Tckn, "12-AB")]
    [InlineData(TurkishPiiKind.Iban, "not an iban")]
    [InlineData(TurkishPiiKind.Phone, "call me")]
    public void Unrecognized_input_is_masked_completely(TurkishPiiKind kind, string value)
    {
        var masked = TurkishPiiMasker.Mask(kind, value);
        Assert.DoesNotContain(masked, char.IsLetterOrDigit);
    }

    [Theory]
    [InlineData(TurkishPiiKind.Address)]
    [InlineData(TurkishPiiKind.DateOfBirth)]
    public void Address_and_birth_date_hide_everything(TurkishPiiKind kind) =>
        Assert.Equal("***", TurkishPiiMasker.Mask(kind, "Örnek Mah. Deneme Sok. No:1"));
}
