namespace KvkkRedaction.Validation;

/// <summary>
/// T.C. kimlik numarası (TCKN) validation.
/// </summary>
/// <remarks>
/// A TCKN has 11 digits and the first digit is not zero. With d1..d11 as the digits:
/// d10 = ((d1 + d3 + d5 + d7 + d9) * 7 - (d2 + d4 + d6 + d8)) mod 10, and
/// d11 = (d1 + d2 + ... + d10) mod 10.
/// </remarks>
public static class Tckn
{
    /// <summary>Number of digits in a TCKN.</summary>
    public const int Length = 11;

    /// <summary>Returns true when <paramref name="value"/> is exactly 11 digits with valid check digits.</summary>
    public static bool IsValid(ReadOnlySpan<char> value)
    {
        if (value.Length != Length || value[0] == '0')
        {
            return false;
        }

        foreach (var c in value)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }
        }

        var (d10, d11) = ComputeCheckDigits(value[..9]);
        return value[9] - '0' == d10 && value[10] - '0' == d11;
    }

    /// <summary>Returns true when <paramref name="value"/> is a valid TCKN.</summary>
    public static bool IsValid(string? value) => value is not null && IsValid(value.AsSpan());

    /// <summary>
    /// Computes the 10th and 11th digits for the first nine digits of a TCKN.
    /// </summary>
    /// <exception cref="ArgumentException">The input is not nine ASCII digits.</exception>
    public static (int Tenth, int Eleventh) ComputeCheckDigits(ReadOnlySpan<char> firstNine)
    {
        if (firstNine.Length != 9)
        {
            throw new ArgumentException("Exactly nine digits are required.", nameof(firstNine));
        }

        int odd = 0, even = 0;
        for (var i = 0; i < 9; i++)
        {
            var c = firstNine[i];
            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException("Only ASCII digits are allowed.", nameof(firstNine));
            }

            var d = c - '0';
            if (i % 2 == 0)
            {
                odd += d;
            }
            else
            {
                even += d;
            }
        }

        var tenth = (((odd * 7) - even) % 10 + 10) % 10;
        var eleventh = (odd + even + tenth) % 10;
        return (tenth, eleventh);
    }
}
