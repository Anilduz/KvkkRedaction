namespace KvkkRedaction.Validation;

/// <summary>
/// Vergi kimlik numarası (VKN) validation, using the 10-digit checksum published by the
/// Turkish Revenue Administration (GİB).
/// </summary>
public static class Vkn
{
    /// <summary>Number of digits in a VKN.</summary>
    public const int Length = 10;

    /// <summary>Returns true when <paramref name="value"/> is exactly 10 digits with a valid check digit.</summary>
    public static bool IsValid(ReadOnlySpan<char> value)
    {
        if (value.Length != Length)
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

        return value[9] - '0' == ComputeCheckDigit(value[..9]);
    }

    /// <summary>Returns true when <paramref name="value"/> is a valid VKN.</summary>
    public static bool IsValid(string? value) => value is not null && IsValid(value.AsSpan());

    /// <summary>Computes the last digit of a VKN from its first nine digits.</summary>
    /// <exception cref="ArgumentException">The input is not nine ASCII digits.</exception>
    public static int ComputeCheckDigit(ReadOnlySpan<char> firstNine)
    {
        if (firstNine.Length != 9)
        {
            throw new ArgumentException("Exactly nine digits are required.", nameof(firstNine));
        }

        var sum = 0;
        for (var i = 0; i < 9; i++)
        {
            var c = firstNine[i];
            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException("Only ASCII digits are allowed.", nameof(firstNine));
            }

            var tmp = (c - '0' + (9 - i)) % 10;
            var v = (tmp * (1 << (9 - i))) % 9;
            if (tmp != 0 && v == 0)
            {
                v = 9;
            }

            sum += v;
        }

        return (10 - (sum % 10)) % 10;
    }
}
