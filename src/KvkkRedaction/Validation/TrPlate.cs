namespace KvkkRedaction.Validation;

/// <summary>A parsed Turkish license plate.</summary>
/// <param name="ProvinceCode">Two-digit province code, 01–81.</param>
/// <param name="Letters">One to three letters.</param>
/// <param name="Number">Two to four digits.</param>
public readonly record struct TrPlateNumber(string ProvinceCode, string Letters, string Number)
{
    /// <summary>Normalized form without spaces, e.g. 34ABC123.</summary>
    public string Compact => ProvinceCode + Letters + Number;

    /// <inheritdoc />
    public override string ToString() => $"{ProvinceCode} {Letters} {Number}";
}

/// <summary>
/// Turkish civilian license plate format: province code 01–81, then 1–3 letters, then digits.
/// One letter takes four digits, two letters take three or four digits, three letters take two or three digits.
/// </summary>
/// <remarks>
/// Ç, Ğ, İ, Ö, Ş, Ü and Q, W, X are not used on plates. Diplomatic, military and other special plates are not covered.
/// </remarks>
public static class TrPlate
{
    /// <summary>Tries to parse a plate written with or without spaces, e.g. "34 ABC 123" or "06AB1234".</summary>
    public static bool TryParse(ReadOnlySpan<char> value, out TrPlateNumber plate)
    {
        plate = default;
        Span<char> buffer = stackalloc char[12];
        var n = 0;
        foreach (var c in value)
        {
            if (c is ' ' or '-' or '\u00A0')
            {
                continue;
            }

            if (n == buffer.Length)
            {
                return false;
            }

            buffer[n++] = char.ToUpperInvariant(c);
        }

        ReadOnlySpan<char> s = buffer[..n];
        if (s.Length < 5 || !char.IsAsciiDigit(s[0]) || !char.IsAsciiDigit(s[1]))
        {
            return false;
        }

        var province = ((s[0] - '0') * 10) + (s[1] - '0');
        if (province is < 1 or > 81)
        {
            return false;
        }

        var i = 2;
        while (i < s.Length && char.IsAsciiLetterUpper(s[i]))
        {
            if (s[i] is 'Q' or 'W' or 'X')
            {
                return false;
            }

            i++;
        }

        var letters = i - 2;
        var digits = s.Length - i;
        for (var j = i; j < s.Length; j++)
        {
            if (!char.IsAsciiDigit(s[j]))
            {
                return false;
            }
        }

        var ok = letters switch
        {
            1 => digits == 4,
            2 => digits is 3 or 4,
            3 => digits is 2 or 3,
            _ => false,
        };

        if (!ok || s[i] == '0' && digits > 0 && AllZero(s[i..]))
        {
            return false;
        }

        plate = new TrPlateNumber(s[..2].ToString(), s[2..i].ToString(), s[i..].ToString());
        return true;
    }

    /// <summary>Returns true when the value is a Turkish license plate.</summary>
    public static bool IsValid(string? value) => value is not null && TryParse(value, out _);

    private static bool AllZero(ReadOnlySpan<char> s)
    {
        foreach (var c in s)
        {
            if (c != '0')
            {
                return false;
            }
        }

        return true;
    }
}
