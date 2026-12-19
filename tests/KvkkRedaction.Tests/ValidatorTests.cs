using KvkkRedaction.Testing;
using KvkkRedaction.Validation;

namespace KvkkRedaction.Tests;

public class TcknTests
{
    public static TheoryData<int> Seeds => [1, 2, 3, 42, 1001, 2024, 31337, 65535];

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Generated_numbers_are_valid(int seed)
    {
        var gen = new FakeTurkishData(seed);
        for (var i = 0; i < 200; i++)
        {
            var tckn = gen.Tckn();
            Assert.True(Tckn.IsValid(tckn), tckn);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567890")]      // 10 digits
    [InlineData("123456789012")]    // 12 digits
    [InlineData("11111111111")]     // 11th digit wrong
    [InlineData("1234567890a")]
    [InlineData("12345 678901")]
    public void Malformed_values_are_rejected(string value) => Assert.False(Tckn.IsValid(value));

    [Fact]
    public void Leading_zero_is_rejected_even_with_matching_check_digits()
    {
        var (d10, d11) = Tckn.ComputeCheckDigits("012345678");
        Assert.False(Tckn.IsValid($"012345678{d10}{d11}"));
    }

    [Fact]
    public void Changing_any_single_check_digit_invalidates()
    {
        var tckn = new FakeTurkishData(7).Tckn();
        for (var pos = 9; pos < 11; pos++)
        {
            var chars = tckn.ToCharArray();
            chars[pos] = (char)('0' + ((chars[pos] - '0' + 1) % 10));
            Assert.False(Tckn.IsValid(new string(chars)));
        }
    }

    [Fact]
    public void Check_digit_formula_matches_hand_calculation()
    {
        // 1,2,3,4,5,6,7,8,9: odd = 1+3+5+7+9 = 25, even = 2+4+6+8 = 20
        // d10 = (25*7 - 20) mod 10 = 155 mod 10 = 5; d11 = (25 + 20 + 5) mod 10 = 0
        Assert.Equal((5, 0), Tckn.ComputeCheckDigits("123456789"));
    }

    [Fact]
    public void Negative_intermediate_value_is_handled()
    {
        // odd = 1, even = 36 -> 7 - 36 = -29 -> d10 must be 1, d11 = (1 + 36 + 1) mod 10 = 8
        Assert.Equal((1, 8), Tckn.ComputeCheckDigits("190909090"));
    }
}

public class VknTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    [InlineData(4242)]
    public void Generated_numbers_are_valid(int seed)
    {
        var gen = new FakeTurkishData(seed);
        for (var i = 0; i < 200; i++)
        {
            Assert.True(Vkn.IsValid(gen.Vkn()));
        }
    }

    [Fact]
    public void Exactly_one_check_digit_is_valid()
    {
        var vkn = new FakeTurkishData(5).Vkn();
        var valid = Enumerable.Range(0, 10).Count(d => Vkn.IsValid(vkn[..9] + d));
        Assert.Equal(1, valid);
    }

    [Theory]
    [InlineData("123456789")]
    [InlineData("12345678901")]
    [InlineData("12345678a0")]
    [InlineData(null)]
    public void Malformed_values_are_rejected(string? value) => Assert.False(Vkn.IsValid(value));
}

public class TrIbanTests
{
    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(30)]
    public void Generated_ibans_are_valid_in_compact_and_grouped_form(int seed)
    {
        var gen = new FakeTurkishData(seed);
        for (var i = 0; i < 100; i++)
        {
            var iban = gen.Iban();
            Assert.Equal(TrIban.Length, iban.Length);
            Assert.True(TrIban.IsValid(iban));
            Assert.True(TrIban.IsValid(TrIban.Format(iban)));
            Assert.True(TrIban.IsValid(iban.ToLowerInvariant()));
        }
    }

    [Fact]
    public void Wrong_check_digits_fail_mod97()
    {
        var iban = new FakeTurkishData(1).Iban();
        var check = int.Parse(iban.AsSpan(2, 2));
        var tampered = $"TR{(check + 1) % 100:00}{iban[4..]}";
        Assert.False(TrIban.IsValid(tampered));
    }

    [Fact]
    public void Swapped_digits_fail_mod97()
    {
        var iban = new FakeTurkishData(2).Iban();
        var chars = iban.ToCharArray();
        var i = Enumerable.Range(10, 15).First(k => chars[k] != chars[k + 1]);
        (chars[i], chars[i + 1]) = (chars[i + 1], chars[i]);
        Assert.False(TrIban.IsValid(new string(chars)));
    }

    [Theory]
    [InlineData("DE89370400440532013000")] // valid German IBAN, not TR
    [InlineData("TR12")]
    [InlineData("TR1200061000000012345678901")] // 27 characters
    [InlineData("TR12000610000000123456789A")]
    public void Non_turkish_or_malformed_values_are_rejected(string value) => Assert.False(TrIban.IsValid(value));

    [Fact]
    public void Format_groups_by_four()
    {
        var iban = new FakeTurkishData(3).Iban();
        var formatted = TrIban.Format(iban)!;
        Assert.Equal(7, formatted.Split(' ').Length);
        Assert.Equal(iban, formatted.Replace(" ", ""));
    }
}

public class TrPhoneTests
{
    [Theory]
    [InlineData("+90 532 000 00 01")]
    [InlineData("+905320000001")]
    [InlineData("0090 532 000 00 01")]
    [InlineData("905320000001")]
    [InlineData("0532 000 00 01")]
    [InlineData("(0532) 000 00 01")]
    [InlineData("0 (532) 000-00-01")]
    [InlineData("532.000.00.01")]
    [InlineData("5320000001")]
    public void Mobile_formats_normalize_to_e164(string input)
    {
        Assert.True(TrPhone.TryNormalize(input, out var number));
        Assert.Equal("+905320000001", number.E164);
        Assert.Equal(TrPhoneType.Mobile, number.Type);
    }

    [Theory]
    [InlineData("0212 000 00 00", TrPhoneType.Landline)]
    [InlineData("+90 312 000 00 00", TrPhoneType.Landline)]
    [InlineData("0850 000 00 00", TrPhoneType.NonGeographic)]
    public void Landline_and_850_numbers_are_recognized(string input, TrPhoneType type)
    {
        Assert.True(TrPhone.TryNormalize(input, out var number));
        Assert.Equal(type, number.Type);
    }

    [Theory]
    [InlineData("+44 20 7946 0000")]  // not Turkey
    [InlineData("0123 456 78 90")]    // area code cannot start with 1
    [InlineData("0532 000 00")]       // too short
    [InlineData("0532 000 00 001")]   // too long
    [InlineData("0800 000 00 00")]    // 8xx other than 850
    [InlineData("0532-000-00-0x")]
    [InlineData("444 0 000")]
    public void Invalid_numbers_are_rejected(string input) => Assert.False(TrPhone.TryNormalize(input, out _));

    [Fact]
    public void Display_format_groups_digits() =>
        Assert.Equal("+90 532 000 00 01", TrPhone.TryNormalize("05320000001", out var n) ? n.Display : null);
}

public class TrPlateTests
{
    [Theory]
    [InlineData("34 ABC 123", "34", "ABC", "123")]
    [InlineData("06 AB 1234", "06", "AB", "1234")]
    [InlineData("35 A 1234", "35", "A", "1234")]
    [InlineData("81ZY987", "81", "ZY", "987")]
    [InlineData("01 abc 12", "01", "ABC", "12")]
    public void Valid_plates_parse(string input, string province, string letters, string number)
    {
        Assert.True(TrPlate.TryParse(input, out var plate));
        Assert.Equal((province, letters, number), (plate.ProvinceCode, plate.Letters, plate.Number));
    }

    [Theory]
    [InlineData("00 ABC 123")]  // province 00
    [InlineData("82 ABC 123")]  // province 82
    [InlineData("34 A 123")]    // one letter needs four digits
    [InlineData("34 ABC 1234")] // three letters take at most three digits
    [InlineData("34 ABCD 12")]
    [InlineData("34 QW 123")]   // Q and W are not used
    [InlineData("34 AB 000")]
    public void Invalid_plates_are_rejected(string input) => Assert.False(TrPlate.IsValid(input));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Generated_plates_are_valid(int seed)
    {
        var gen = new FakeTurkishData(seed);
        for (var i = 0; i < 100; i++)
        {
            Assert.True(TrPlate.IsValid(gen.Plate()));
        }
    }
}

public class EmailAddressTests
{
    [Theory]
    [InlineData("ayse.kaya@example.com", true)]
    [InlineData("a+tag@sub.example.com", true)]
    [InlineData("no-at-sign.example.com", false)]
    [InlineData("@example.com", false)]
    [InlineData("two@@example.com", false)]
    [InlineData("user@localhost", false)]
    public void Recognizes_basic_syntax(string value, bool expected) => Assert.Equal(expected, EmailAddress.IsValid(value));
}
