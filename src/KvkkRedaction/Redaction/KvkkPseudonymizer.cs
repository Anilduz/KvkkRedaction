using System.Security.Cryptography;
using System.Text;
using KvkkRedaction.Validation;

namespace KvkkRedaction.Redaction;

/// <summary>
/// Keyed HMAC-SHA256 pseudonymization. Values are normalized first, so "0532 000 00 00" and "+905320000000"
/// produce the same pseudonym.
/// </summary>
public sealed class KvkkPseudonymizer
{
    private readonly byte[] _key;
    private readonly int _length;

    /// <summary>Creates a pseudonymizer with the given key.</summary>
    /// <param name="key">HMAC key, at least 32 bytes.</param>
    /// <param name="length">Hex characters to keep (8–64).</param>
    public KvkkPseudonymizer(byte[] key, int length = 16)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length < KvkkRedactionOptions.MinimumKeyLength)
        {
            throw new ArgumentException($"The key must be at least {KvkkRedactionOptions.MinimumKeyLength} bytes.", nameof(key));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(length, 8);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, 64);
        _key = (byte[])key.Clone();
        _length = length;
    }

    /// <summary>Returns a pseudonym such as <c>tckn:9f2c4e1a7b3d5c60</c>.</summary>
    public string Pseudonymize(TurkishPiiKind kind, string value)
    {
        var normalized = Normalize(kind, value);
        var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(normalized));
        return Prefix(kind) + ":" + Convert.ToHexString(hash).ToLowerInvariant()[.._length];
    }

    internal static string Prefix(TurkishPiiKind kind) => kind switch
    {
        TurkishPiiKind.Tckn => "tckn",
        TurkishPiiKind.Vkn => "vkn",
        TurkishPiiKind.Iban => "iban",
        TurkishPiiKind.Phone => "phone",
        TurkishPiiKind.Email => "email",
        TurkishPiiKind.Plate => "plate",
        TurkishPiiKind.Address => "address",
        TurkishPiiKind.DateOfBirth => "dob",
        TurkishPiiKind.PersonName => "name",
        _ => "pii",
    };

    internal static string Normalize(TurkishPiiKind kind, string value)
    {
        var trimmed = value.Trim();
        return kind switch
        {
            TurkishPiiKind.Tckn or TurkishPiiKind.Vkn => new string(trimmed.Where(char.IsAsciiDigit).ToArray()),
            TurkishPiiKind.Iban => TrIban.Normalize(trimmed) ?? trimmed.ToUpperInvariant(),
            TurkishPiiKind.Phone => TrPhone.ToE164(trimmed) ?? trimmed,
            TurkishPiiKind.Email => trimmed.ToLowerInvariant(),
            TurkishPiiKind.Plate => TrPlate.TryParse(trimmed, out var p) ? p.Compact : trimmed.ToUpperInvariant(),
            TurkishPiiKind.PersonName => trimmed.ToUpper(System.Globalization.CultureInfo.GetCultureInfo("tr-TR")),
            _ => trimmed,
        };
    }
}
