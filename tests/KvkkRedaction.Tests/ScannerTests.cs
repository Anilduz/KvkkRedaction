using KvkkRedaction.Scanning;
using KvkkRedaction.Testing;
using KvkkRedaction.Validation;

namespace KvkkRedaction.Tests;

public class ScannerTests
{
    private readonly FakeTurkishData _fake = new(2026);
    private readonly TurkishPiiScanner _scanner = TurkishPiiScanner.Default;

    private string InvalidTckn()
    {
        var tckn = _fake.Tckn();
        return tckn[..10] + (char)('0' + ((tckn[10] - '0' + 1) % 10));
    }

    [Fact]
    public void Finds_valid_tckn_in_log_line()
    {
        var tckn = _fake.Tckn();
        var text = $"Login failed for user tckn={tckn} from 10.0.0.12";
        var m = Assert.Single(_scanner.Find(text));
        Assert.Equal(TurkishPiiKind.Tckn, m.Kind);
        Assert.Equal(tckn, m.Value);
        Assert.Equal(text.IndexOf(tckn, StringComparison.Ordinal), m.Index);
    }

    [Fact]
    public void Eleven_digit_number_failing_checksum_is_not_masked()
    {
        var text = $"Order {InvalidTckn()} shipped";
        Assert.Empty(_scanner.Find(text));
        Assert.Equal(text, _scanner.Mask(text));
    }

    [Fact]
    public void Masks_everything_in_a_mixed_message()
    {
        var tckn = _fake.Tckn();
        var iban = TrIban.Format(_fake.Iban())!;
        var text = $"Müşteri {tckn}, IBAN {iban}, tel 0532 000 00 34, e-posta deneme.kisi@example.com, araç 34 ABC 123.";
        var masked = _scanner.Mask(text);

        Assert.DoesNotContain(tckn, masked);
        Assert.DoesNotContain(iban, masked);
        Assert.DoesNotContain("deneme.kisi", masked);
        Assert.Contains($"{tckn[..3]}******{tckn[9..]}", masked);
        Assert.Contains("+90 5** *** ** 34", masked);
        Assert.Contains("d***@example.com", masked);
        Assert.Contains("34 *** ***", masked);
        Assert.Contains("**** **** **** ****", masked);
        Assert.EndsWith(".", masked);
    }

    [Theory]
    [InlineData("Order #20240512-000123 created at 2024-05-12T10:30:00Z")]
    [InlineData("Invoice 12.05.2024 total 1.234.567,89 TL")]
    [InlineData("Request took 1234567890 ticks")]               // 10 digits, operator digit 2
    [InlineData("Unix time 1715508000 and 1715508000123 ms")]
    [InlineData("Server 192.168.100.200 port 8080")]
    [InlineData("Build 10.0.116 on 2026-12-19 14:05:33")]
    [InlineData("GUID 3f2504e0-4f89-11d3-9a0c-0305e82c3301")]
    [InlineData("Disk 10 GB 512 MB free, 20 MB 1024 blocks")]
    [InlineData("Version 12 RC 2, sprint 34 AB")]
    [InlineData("Amount 12345678901.50 USD")]                  // decimal, not an identifier
    [InlineData("SKU ABC12345678901 restocked")]               // part of a larger token
    public void Tricky_text_without_pii_is_left_alone(string text)
    {
        Assert.Empty(_scanner.Find(text));
        Assert.Equal(text, _scanner.Mask(text));
    }

    [Fact]
    public void Url_paths_with_long_ids_are_left_alone()
    {
        var text = $"GET /api/orders/{InvalidTckn()}/items?page=2";
        Assert.Empty(_scanner.Find(text));
    }

    [Fact]
    public void Vkn_needs_context_by_default()
    {
        var vkn = _fake.Vkn();
        Assert.Empty(_scanner.Find($"Ref {vkn} processed"));
        var m = Assert.Single(_scanner.Find($"Vergi Kimlik No: {vkn}"));
        Assert.Equal(TurkishPiiKind.Vkn, m.Kind);
        Assert.Single(_scanner.Find($"VKN={vkn}"));
        Assert.Single(_scanner.Find($"VERGİ NO {vkn}"));
    }

    [Fact]
    public void Vkn_context_requirement_can_be_turned_off()
    {
        var vkn = _fake.Vkn();
        var scanner = new TurkishPiiScanner(new TurkishPiiScannerOptions { RequireVknContext = false, Kinds = PiiScanKinds.Vkn });
        Assert.Single(scanner.Find($"Ref {vkn} processed"));
    }

    [Fact]
    public void Vkn_with_invalid_checksum_is_ignored_even_with_context()
    {
        var vkn = _fake.Vkn();
        var bad = vkn[..9] + (char)('0' + ((vkn[9] - '0' + 1) % 10));
        Assert.Empty(_scanner.Find($"VKN: {bad}"));
    }

    [Theory]
    [InlineData("Arayın: +90 532 000 00 34")]
    [InlineData("tel:05320000034")]
    [InlineData("Phone (0532) 000-00-34 ext")]
    [InlineData("SMS gönderildi 905320000034")]
    [InlineData("Cep 5320000034")]
    [InlineData("Ofis 0212 000 00 34")]
    [InlineData("Çağrı merkezi 0850 000 00 34")]
    public void Phone_numbers_are_found(string text)
    {
        var m = Assert.Single(_scanner.Find(text));
        Assert.Equal(TurkishPiiKind.Phone, m.Kind);
        Assert.EndsWith("34", m.NormalizedValue);
    }

    [Theory]
    [InlineData("Trace 2120000034 done")]   // bare 10 digits, landline-like: too ambiguous
    [InlineData("Id 5120000034")]           // bare 10 digits, 51x is not a mobile operator range
    public void Ambiguous_bare_numbers_are_not_phones(string text) => Assert.Empty(_scanner.Find(text));

    [Fact]
    public void Bare_mobile_detection_can_be_turned_off()
    {
        var scanner = new TurkishPiiScanner(new TurkishPiiScannerOptions { DetectBareMobileNumbers = false });
        Assert.Empty(scanner.Find("Cep 5320000034"));
        Assert.Single(scanner.Find("Cep 0532 000 00 34"));
    }

    [Fact]
    public void Iban_with_bad_checksum_is_ignored()
    {
        var iban = _fake.Iban();
        var bad = iban[..25] + (char)('0' + ((iban[25] - '0' + 1) % 10));
        Assert.Empty(_scanner.Find($"IBAN: {bad}"));
        Assert.Single(_scanner.Find($"IBAN: {iban}"));
    }

    [Fact]
    public void Iban_digits_are_not_reported_again_as_other_kinds()
    {
        var iban = TrIban.Format(_fake.Iban())!;
        var m = Assert.Single(_scanner.Find($"Pay to {iban} today"));
        Assert.Equal(TurkishPiiKind.Iban, m.Kind);
        Assert.Equal(iban, m.Value);
    }

    [Fact]
    public void Several_values_are_returned_in_order()
    {
        var a = _fake.Tckn();
        var b = _fake.Tckn();
        var matches = _scanner.Find($"{b} ve {a} ve test@example.com");
        Assert.Equal(3, matches.Count);
        Assert.True(matches[0].Index < matches[1].Index && matches[1].Index < matches[2].Index);
    }

    [Fact]
    public void Kinds_option_limits_detection()
    {
        var scanner = new TurkishPiiScanner(new TurkishPiiScannerOptions { Kinds = PiiScanKinds.Email });
        var tckn = _fake.Tckn();
        var m = Assert.Single(scanner.Find($"{tckn} test@example.com"));
        Assert.Equal(TurkishPiiKind.Email, m.Kind);
    }

    [Fact]
    public void Replace_uses_custom_replacement()
    {
        var text = $"id {_fake.Tckn()} mail test@example.com";
        var replaced = _scanner.Replace(text, m => $"<{m.Kind}>");
        Assert.Equal("id <Tckn> mail <Email>", replaced);
    }

    [Fact]
    public void Exception_message_is_scrubbed()
    {
        var tckn = _fake.Tckn();
        var ex = new InvalidOperationException($"Duplicate key: Customers.NationalId = '{tckn}'");
        Assert.DoesNotContain(tckn, _scanner.Mask(ex.Message));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("hiç rakam yok")]
    public void Empty_or_digitless_text_is_fine(string? text)
    {
        Assert.Empty(_scanner.Find(text));
        Assert.Equal(text ?? string.Empty, _scanner.Mask(text));
    }

    [Fact]
    public void Scanner_precision_on_random_eleven_digit_numbers()
    {
        // About 1 in 100 random 11-digit numbers passes the TCKN checksum; the rest must not be touched.
        var random = new Random(9);
        var hits = 0;
        for (var i = 0; i < 2000; i++)
        {
            var n = random.NextInt64(10_000_000_000, 99_999_999_999).ToString();
            if (_scanner.Find($"order {n}").Count > 0)
            {
                Assert.True(Tckn.IsValid(n));
                hits++;
            }
        }

        Assert.InRange(hits, 1, 60);
    }
}
