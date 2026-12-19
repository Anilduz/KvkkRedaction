using System.Text;

namespace KvkkRedaction.Validation;

/// <summary>
/// Turkish IBAN validation: country code TR, total length 26, ISO 13616 mod-97 check.
/// </summary>
/// <remarks>Layout: TR + 2 check digits + 5-digit bank code + 1 reserve digit + 16-digit account number.</remarks>
public static class TrIban
{
    /// <summary>Length of a Turkish IBAN without spaces.</summary>
    public const int Length = 26;

    /// <summary>
    /// Removes spaces and dashes and upper-cases the value. Returns null when the result is not
    /// <c>TR</c> followed by 24 digits.
    /// </summary>
    public static string? Normalize(ReadOnlySpan<char> value)
    {
        Span<char> buffer = stackalloc char[Length];
        var n = 0;
        foreach (var c in value)
        {
            if (c is ' ' or '-' or '\u00A0')
            {
                continue;
            }

            if (n == Length)
            {
                return null;
            }

            buffer[n++] = char.ToUpperInvariant(c);
        }

        if (n != Length || buffer[0] != 'T' || buffer[1] != 'R')
        {
            return null;
        }

        for (var i = 2; i < Length; i++)
        {
            if (!char.IsAsciiDigit(buffer[i]))
            {
                return null;
            }
        }

        return new string(buffer);
    }

    /// <summary>Returns true when the value (spaces allowed) is a Turkish IBAN with a valid mod-97 checksum.</summary>
    public static bool IsValid(ReadOnlySpan<char> value)
    {
        var normalized = Normalize(value);
        return normalized is not null && Mod97(normalized) == 1;
    }

    /// <summary>Returns true when the value is a valid Turkish IBAN.</summary>
    public static bool IsValid(string? value) => value is not null && IsValid(value.AsSpan());

    /// <summary>Computes the two IBAN check digits for a Turkish BBAN (bank code + reserve digit + account, 22 digits).</summary>
    /// <exception cref="ArgumentException">The BBAN is not 22 digits.</exception>
    public static string ComputeCheckDigits(ReadOnlySpan<char> bban)
    {
        if (bban.Length != 22)
        {
            throw new ArgumentException("A Turkish BBAN has 22 digits.", nameof(bban));
        }

        foreach (var c in bban)
        {
            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException("Only ASCII digits are allowed.", nameof(bban));
            }
        }

        var check = 98 - Mod97(string.Concat("TR00", bban.ToString()));
        return check.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Formats a valid IBAN in groups of four (TR12 3456 ...). Returns null for invalid input.</summary>
    public static string? Format(ReadOnlySpan<char> value)
    {
        var normalized = Normalize(value);
        return normalized is null ? null : GroupByFour(normalized);
    }

    internal static string GroupByFour(string value)
    {
        var sb = new StringBuilder(value.Length + (value.Length / 4));
        for (var i = 0; i < value.Length; i++)
        {
            if (i > 0 && i % 4 == 0)
            {
                sb.Append(' ');
            }

            sb.Append(value[i]);
        }

        return sb.ToString();
    }

    // ISO 7064 mod 97-10 over the rearranged IBAN (first four characters moved to the end, letters as 10..35).
    internal static int Mod97(string iban)
    {
        var remainder = 0;
        for (var i = 0; i < iban.Length; i++)
        {
            var c = iban[(i + 4) % iban.Length];
            if (char.IsAsciiDigit(c))
            {
                remainder = ((remainder * 10) + (c - '0')) % 97;
            }
            else
            {
                var v = char.ToUpperInvariant(c) - 'A' + 10;
                remainder = ((remainder * 100) + v) % 97;
            }
        }

        return remainder;
    }
}
