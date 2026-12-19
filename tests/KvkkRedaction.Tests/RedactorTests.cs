using KvkkRedaction.Redaction;
using KvkkRedaction.Testing;
using Microsoft.Extensions.Compliance.Classification;
using Microsoft.Extensions.Compliance.Redaction;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace KvkkRedaction.Tests;

public class RedactorTests
{
    // Test-only key, generated for this test suite. Never use it anywhere else.
    internal static readonly string TestKey = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)(i * 7)).ToArray());

    private readonly FakeTurkishData _fake = new(77);

    private static IRedactorProvider Build(Action<KvkkRedactionOptions>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddRedaction(r => r.AddKvkkRedaction(configure));
        return services.BuildServiceProvider().GetRequiredService<IRedactorProvider>();
    }

    private static string Redact(IRedactorProvider provider, DataClassification classification, string value) =>
        provider.GetRedactor(classification).Redact(value);

    [Fact]
    public void Default_mode_masks_each_kind()
    {
        var provider = Build();
        var tckn = _fake.Tckn();
        Assert.Equal($"{tckn[..3]}******{tckn[9..]}", Redact(provider, TurkishDataTaxonomy.Tckn, tckn));
        Assert.Equal("+90 5** *** ** 34", Redact(provider, TurkishDataTaxonomy.Phone, "0532 000 00 34"));
        Assert.Equal("t***@example.com", Redact(provider, TurkishDataTaxonomy.Email, "test.user@example.com"));
        Assert.StartsWith("TR", Redact(provider, TurkishDataTaxonomy.Iban, _fake.Iban()));
    }

    [Fact]
    public void Erase_mode_returns_empty_string()
    {
        var provider = Build(o => o.DefaultMode = RedactionMode.Erase);
        Assert.Equal(string.Empty, Redact(provider, TurkishDataTaxonomy.Tckn, _fake.Tckn()));
        Assert.Equal(string.Empty, Redact(provider, TurkishDataTaxonomy.Email, "test.user@example.com"));
    }

    [Fact]
    public void Per_kind_mode_overrides_default()
    {
        var provider = Build(o =>
        {
            o.DefaultMode = RedactionMode.Mask;
            o.Modes[TurkishPiiKind.Email] = RedactionMode.Erase;
        });

        Assert.Equal(string.Empty, Redact(provider, TurkishDataTaxonomy.Email, "test.user@example.com"));
        Assert.Equal("34 *** ***", Redact(provider, TurkishDataTaxonomy.Plate, "34 ABC 123"));
    }

    [Fact]
    public void Pseudonyms_are_deterministic_prefixed_and_format_independent()
    {
        var provider = Build(o =>
        {
            o.DefaultMode = RedactionMode.Pseudonymize;
            o.HmacKey = TestKey;
        });

        var a = Redact(provider, TurkishDataTaxonomy.Phone, "0532 000 00 34");
        var b = Redact(provider, TurkishDataTaxonomy.Phone, "+90 (532) 000-00-34");
        Assert.Equal(a, b);
        Assert.Matches("^phone:[0-9a-f]{16}$", a);
        Assert.NotEqual(a, Redact(provider, TurkishDataTaxonomy.Phone, "0532 000 00 35"));
    }

    [Fact]
    public void Different_keys_give_different_pseudonyms()
    {
        var tckn = _fake.Tckn();
        var otherKey = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)(255 - i)).ToArray());
        var p1 = Redact(Build(o => { o.DefaultMode = RedactionMode.Pseudonymize; o.HmacKey = TestKey; }), TurkishDataTaxonomy.Tckn, tckn);
        var p2 = Redact(Build(o => { o.DefaultMode = RedactionMode.Pseudonymize; o.HmacKey = otherKey; }), TurkishDataTaxonomy.Tckn, tckn);
        Assert.NotEqual(p1, p2);
        Assert.DoesNotContain(tckn, p1);
    }

    [Fact]
    public void Pseudonymize_without_key_fails_options_validation()
    {
        var services = new ServiceCollection();
        services.AddRedaction(r => r.AddKvkkRedaction(o => o.DefaultMode = RedactionMode.Pseudonymize));
        var sp = services.BuildServiceProvider();
        Assert.Throws<OptionsValidationException>(() => sp.GetRequiredService<IOptions<KvkkRedactionOptions>>().Value);
    }

    [Fact]
    public void Short_key_is_rejected()
    {
        var options = new KvkkRedactionOptions { DefaultMode = RedactionMode.Pseudonymize, HmacKey = Convert.ToBase64String(new byte[16]) };
        Assert.NotNull(options.Validate());
        Assert.Throws<ArgumentException>(() => new KvkkPseudonymizer(new byte[16]));
    }

    [Theory]
    [InlineData("Health")]
    [InlineData("Religion")]
    [InlineData("Biometric")]
    [InlineData("CriminalRecord")]
    public void Special_categories_are_always_erased(string name)
    {
        var provider = Build(o => o.DefaultMode = RedactionMode.Mask);
        var classification = new DataClassification(TurkishDataTaxonomy.SpecialCategoryTaxonomyName, name);
        Assert.Equal(string.Empty, Redact(provider, classification, "any sensitive text"));
    }

    [Fact]
    public void Options_bind_from_configuration()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["KvkkRedaction:DefaultMode"] = "Erase",
            ["KvkkRedaction:Modes:Tckn"] = "Pseudonymize",
            ["KvkkRedaction:HmacKey"] = TestKey,
        }).Build();

        var services = new ServiceCollection();
        services.AddRedaction(r => r.AddKvkkRedaction(config.GetSection("KvkkRedaction")));
        var provider = services.BuildServiceProvider().GetRequiredService<IRedactorProvider>();

        Assert.StartsWith("tckn:", Redact(provider, TurkishDataTaxonomy.Tckn, _fake.Tckn()));
        Assert.Equal(string.Empty, Redact(provider, TurkishDataTaxonomy.Email, "test.user@example.com"));
    }

    [Fact]
    public void Taxonomy_lookup_covers_every_kind()
    {
        foreach (var kind in Enum.GetValues<TurkishPiiKind>())
        {
            var c = TurkishDataTaxonomy.For(kind);
            Assert.Equal(TurkishDataTaxonomy.TaxonomyName, c.TaxonomyName);
            Assert.False(TurkishDataTaxonomy.IsSpecialCategory(c));
        }

        Assert.All(TurkishDataTaxonomy.SpecialCategories, c => Assert.True(TurkishDataTaxonomy.IsSpecialCategory(c)));
    }

    [Fact]
    public void Attributes_carry_the_right_classification()
    {
        Assert.Equal(TurkishDataTaxonomy.Tckn, new TcknAttribute().Classification);
        Assert.Equal(TurkishDataTaxonomy.Iban, new TrIbanAttribute().Classification);
        Assert.Equal(TurkishDataTaxonomy.Health, new HealthDataAttribute().Classification);
    }
}

public class DiscriminatorTests
{
    [Theory]
    [InlineData("12345678901:NationalId", "12345678901")]
    [InlineData("deneme@example.com:Email", "deneme@example.com")]
    [InlineData("Örnek Mah. No:1", "Örnek Mah. No:1")]       // suffix starts with a digit
    [InlineData("tel:0532 000 00 34", "tel:0532 000 00 34")] // suffix has spaces
    [InlineData("plain", "plain")]
    public void Strips_only_identifier_like_suffixes(string input, string expected) =>
        Assert.Equal(expected, KvkkRedactor.StripDiscriminator(input).ToString());
}
