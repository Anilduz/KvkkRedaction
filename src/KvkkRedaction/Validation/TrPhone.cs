namespace KvkkRedaction.Validation;

/// <summary>The kind of a Turkish phone number.</summary>
public enum TrPhoneType
{
    /// <summary>Mobile number (5xx).</summary>
    Mobile,

    /// <summary>Geographic landline number (2xx, 3xx, 4xx area codes).</summary>
    Landline,

    /// <summary>Non-geographic 850 number.</summary>
    NonGeographic,
}

/// <summary>A normalized Turkish phone number.</summary>
/// <param name="NationalNumber">The 10-digit national significant number, e.g. 5XXXXXXXXX.</param>
/// <param name="Type">Mobile, landline or 850.</param>
public readonly record struct TrPhoneNumber(string NationalNumber, TrPhoneType Type)
{
    /// <summary>E.164 form, e.g. +905XXXXXXXXX.</summary>
    public string E164 => "+90" + NationalNumber;

    /// <summary>Display form, e.g. +90 5XX XXX XX XX.</summary>
    public string Display =>
        $"+90 {NationalNumber[..3]} {NationalNumber.Substring(3, 3)} {NationalNumber.Substring(6, 2)} {NationalNumber.Substring(8, 2)}";

    /// <inheritdoc />
    public override string ToString() => E164;
}

/// <summary>
/// Turkish phone number normalization. Accepts +90, 0090, 90 and 0 prefixes as well as spaces,
/// dashes, dots and parentheses.
/// </summary>
public static class TrPhone
{
    /// <summary>Tries to normalize <paramref name="value"/> to a Turkish phone number.</summary>
    public static bool TryNormalize(ReadOnlySpan<char> value, out TrPhoneNumber number)
    {
        number = default;
        Span<char> digits = stackalloc char[16];
        var n = 0;
        var plus = false;
        foreach (var c in value)
        {
            if (char.IsAsciiDigit(c))
            {
                if (n == digits.Length)
                {
                    return false;
                }

                digits[n++] = c;
            }
            else if (c == '+' && n == 0 && !plus)
            {
                plus = true;
            }
            else if (c is not (' ' or '-' or '.' or '(' or ')' or '/' or '\u00A0'))
            {
                return false;
            }
        }

        ReadOnlySpan<char> d = digits[..n];
        if (plus)
        {
            if (!d.StartsWith("90"))
            {
                return false;
            }

            d = d[2..];
        }
        else if (d.Length == 14 && d.StartsWith("0090"))
        {
            d = d[4..];
        }
        else if (d.Length == 12 && d.StartsWith("90"))
        {
            d = d[2..];
        }
        else if (d.Length == 11 && d[0] == '0')
        {
            d = d[1..];
        }

        if (d.Length != 10)
        {
            return false;
        }

        TrPhoneType type;
        switch (d[0])
        {
            case '5':
                type = TrPhoneType.Mobile;
                break;
            case '2' or '3' or '4':
                type = TrPhoneType.Landline;
                break;
            case '8' when d.StartsWith("850"):
                type = TrPhoneType.NonGeographic;
                break;
            default:
                return false;
        }

        number = new TrPhoneNumber(d.ToString(), type);
        return true;
    }

    /// <summary>Returns true when <paramref name="value"/> normalizes to a Turkish phone number.</summary>
    public static bool IsValid(string? value) => value is not null && TryNormalize(value, out _);

    /// <summary>Returns the E.164 form or null when the input is not a Turkish phone number.</summary>
    public static string? ToE164(string? value) =>
        value is not null && TryNormalize(value, out var number) ? number.E164 : null;
}
