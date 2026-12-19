using KvkkRedaction.Masking;
using Microsoft.Extensions.Compliance.Redaction;
using Microsoft.Extensions.Options;

namespace KvkkRedaction.Redaction;

/// <summary>
/// Base class for the KVKK redactors. The mode (mask, erase, pseudonymize) comes from <see cref="KvkkRedactionOptions"/>.
/// </summary>
public abstract class KvkkRedactor : Redactor
{
    private readonly IOptionsMonitor<KvkkRedactionOptions> _options;
    private Tuple<string, KvkkPseudonymizer>? _pseudonymizer;

    /// <summary>Creates the redactor for <paramref name="kind"/>.</summary>
    protected KvkkRedactor(TurkishPiiKind kind, IOptionsMonitor<KvkkRedactionOptions> options)
    {
        Kind = kind;
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>The kind of data this redactor handles.</summary>
    public TurkishPiiKind Kind { get; }

    /// <inheritdoc />
    public override int GetRedactedLength(ReadOnlySpan<char> input) => Transform(input).Length;

    /// <inheritdoc />
    public override int Redact(ReadOnlySpan<char> source, Span<char> destination)
    {
        var result = Transform(source);
        result.AsSpan().CopyTo(destination);
        return result.Length;
    }

    /// <summary>Applies the configured mode to <paramref name="input"/>.</summary>
    protected virtual string Transform(ReadOnlySpan<char> input)
    {
        if (input.IsEmpty)
        {
            return string.Empty;
        }

        var options = _options.CurrentValue;
        if (options.StripLoggingDiscriminator)
        {
            input = StripDiscriminator(input);
        }

        return options.GetMode(Kind) switch
        {
            RedactionMode.Erase => string.Empty,
            RedactionMode.Pseudonymize => GetPseudonymizer(options).Pseudonymize(Kind, input.ToString()),
            _ => TurkishPiiMasker.Mask(Kind, input.ToString()),
        };
    }

    /// <summary>
    /// Removes the <c>:PropertyName</c> suffix that Microsoft.Extensions.Telemetry appends before redaction when
    /// <c>LoggerRedactionOptions.ApplyDiscriminator</c> is on (the default). The suffix must look like a C# identifier.
    /// </summary>
    internal static ReadOnlySpan<char> StripDiscriminator(ReadOnlySpan<char> input)
    {
        var colon = input.LastIndexOf(':');
        if (colon <= 0 || colon == input.Length - 1)
        {
            return input;
        }

        var suffix = input[(colon + 1)..];
        if (!(char.IsLetter(suffix[0]) || suffix[0] == '_'))
        {
            return input;
        }

        foreach (var c in suffix)
        {
            if (!(char.IsLetterOrDigit(c) || c is '_' or '.'))
            {
                return input;
            }
        }

        return input[..colon];
    }

    private KvkkPseudonymizer GetPseudonymizer(KvkkRedactionOptions options)
    {
        var cacheKey = options.HmacKey + "|" + options.PseudonymLength;
        var cached = _pseudonymizer;
        if (cached is not null && cached.Item1 == cacheKey)
        {
            return cached.Item2;
        }

        var error = options.Validate();
        if (error is not null)
        {
            throw new InvalidOperationException("KvkkRedaction: " + error);
        }

        var created = new KvkkPseudonymizer(Convert.FromBase64String(options.HmacKey!), options.PseudonymLength);
        _pseudonymizer = Tuple.Create(cacheKey, created);
        return created;
    }
}

/// <summary>Redactor for <see cref="TurkishDataTaxonomy.Tckn"/>.</summary>
public sealed class TcknRedactor(IOptionsMonitor<KvkkRedactionOptions> options) : KvkkRedactor(TurkishPiiKind.Tckn, options);

/// <summary>Redactor for <see cref="TurkishDataTaxonomy.Vkn"/>.</summary>
public sealed class VknRedactor(IOptionsMonitor<KvkkRedactionOptions> options) : KvkkRedactor(TurkishPiiKind.Vkn, options);

/// <summary>Redactor for <see cref="TurkishDataTaxonomy.Iban"/>.</summary>
public sealed class TrIbanRedactor(IOptionsMonitor<KvkkRedactionOptions> options) : KvkkRedactor(TurkishPiiKind.Iban, options);

/// <summary>Redactor for <see cref="TurkishDataTaxonomy.Phone"/>.</summary>
public sealed class TrPhoneRedactor(IOptionsMonitor<KvkkRedactionOptions> options) : KvkkRedactor(TurkishPiiKind.Phone, options);

/// <summary>Redactor for <see cref="TurkishDataTaxonomy.Email"/>.</summary>
public sealed class EmailRedactor(IOptionsMonitor<KvkkRedactionOptions> options) : KvkkRedactor(TurkishPiiKind.Email, options);

/// <summary>Redactor for <see cref="TurkishDataTaxonomy.Plate"/>.</summary>
public sealed class TrPlateRedactor(IOptionsMonitor<KvkkRedactionOptions> options) : KvkkRedactor(TurkishPiiKind.Plate, options);

/// <summary>Redactor for <see cref="TurkishDataTaxonomy.Address"/>.</summary>
public sealed class AddressRedactor(IOptionsMonitor<KvkkRedactionOptions> options) : KvkkRedactor(TurkishPiiKind.Address, options);

/// <summary>Redactor for <see cref="TurkishDataTaxonomy.DateOfBirth"/>.</summary>
public sealed class DateOfBirthRedactor(IOptionsMonitor<KvkkRedactionOptions> options) : KvkkRedactor(TurkishPiiKind.DateOfBirth, options);

/// <summary>Redactor for <see cref="TurkishDataTaxonomy.PersonName"/>.</summary>
public sealed class PersonNameRedactor(IOptionsMonitor<KvkkRedactionOptions> options) : KvkkRedactor(TurkishPiiKind.PersonName, options);

/// <summary>
/// Redactor for the KVKK special categories (health, religion, biometric, ...). Always erases, whatever the options say.
/// </summary>
public sealed class SpecialCategoryRedactor : Redactor
{
    /// <inheritdoc />
    public override int GetRedactedLength(ReadOnlySpan<char> input) => 0;

    /// <inheritdoc />
    public override int Redact(ReadOnlySpan<char> source, Span<char> destination) => 0;
}
