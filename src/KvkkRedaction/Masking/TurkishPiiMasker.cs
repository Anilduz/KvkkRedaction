using System.Text;
using KvkkRedaction.Validation;

namespace KvkkRedaction.Masking;

/// <summary>
/// Partial masking for Turkish personal data. Each method keeps just enough to let a human match the value
/// against a record they already have (e.g. the last two digits) and hides the rest.
/// </summary>
/// <remarks>
/// Input that does not match the expected format is masked defensively: every letter and digit becomes '*'.
/// </remarks>
public static class TurkishPiiMasker
{
    /// <summary>The mask character.</summary>
    public const char MaskChar = '*';

    /// <summary>Masks a value of the given kind.</summary>
    public static string Mask(TurkishPiiKind kind, string value) => kind switch
    {
        TurkishPiiKind.Tckn => MaskTckn(value),
        TurkishPiiKind.Vkn => MaskVkn(value),
        TurkishPiiKind.Iban => MaskIban(value),
        TurkishPiiKind.Phone => MaskPhone(value),
        TurkishPiiKind.Email => MaskEmail(value),
        TurkishPiiKind.Plate => MaskPlate(value),
        TurkishPiiKind.PersonName => MaskPersonName(value),
        TurkishPiiKind.Address or TurkishPiiKind.DateOfBirth => value.Length == 0 ? string.Empty : "***",
        _ => MaskAll(value),
    };

    /// <summary>TCKN: <c>123******01</c> (first three and last two digits kept).</summary>
    public static string MaskTckn(string value)
    {
        var digits = DigitsOnly(value);
        return digits.Length == Tckn.Length
            ? string.Concat(digits.AsSpan(0, 3), new string(MaskChar, 6), digits.AsSpan(9, 2))
            : MaskAll(value);
    }

    /// <summary>VKN: <c>12******90</c> (first two and last two digits kept).</summary>
    public static string MaskVkn(string value)
    {
        var digits = DigitsOnly(value);
        return digits.Length == Vkn.Length
            ? string.Concat(digits.AsSpan(0, 2), new string(MaskChar, 6), digits.AsSpan(8, 2))
            : MaskAll(value);
    }

    /// <summary>IBAN: <c>TR12 **** **** **** **** **12 34</c> (country, check digits and last four kept).</summary>
    public static string MaskIban(string value)
    {
        var compact = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (char.IsAsciiLetterOrDigit(c))
            {
                compact.Append(char.ToUpperInvariant(c));
            }
        }

        if (compact.Length < 12 || !char.IsAsciiLetter(compact[0]) || !char.IsAsciiLetter(compact[1]))
        {
            return MaskAll(value);
        }

        for (var i = 4; i < compact.Length - 4; i++)
        {
            compact[i] = MaskChar;
        }

        return TrIban.GroupByFour(compact.ToString());
    }

    /// <summary>Phone: <c>+90 5** *** ** 34</c> (first digit of the national number and last two digits kept).</summary>
    public static string MaskPhone(string value)
    {
        if (!TrPhone.TryNormalize(value, out var number))
        {
            return MaskAll(value);
        }

        var n = number.NationalNumber;
        return $"+90 {n[0]}** *** ** {n.Substring(8, 2)}";
    }

    /// <summary>E-mail: <c>a***@example.com</c> (first character of the local part and the domain kept).</summary>
    public static string MaskEmail(string value)
    {
        var trimmed = value.Trim();
        var at = trimmed.LastIndexOf('@');
        if (at < 0)
        {
            return MaskAll(value);
        }

        var domain = trimmed[(at + 1)..];
        return at == 0 ? "***@" + domain : trimmed[0] + "***@" + domain;
    }

    /// <summary>Plate: <c>34 *** ***</c> (province code kept).</summary>
    public static string MaskPlate(string value) =>
        TrPlate.TryParse(value, out var plate)
            ? $"{plate.ProvinceCode} {new string(MaskChar, plate.Letters.Length)} {new string(MaskChar, plate.Number.Length)}"
            : MaskAll(value);

    /// <summary>Name: <c>A*** Y*****</c> (first letter of each word kept).</summary>
    public static string MaskPersonName(string value)
    {
        var sb = new StringBuilder(value.Length);
        var startOfWord = true;
        foreach (var c in value)
        {
            if (char.IsWhiteSpace(c) || c is '-' or '\'')
            {
                sb.Append(c);
                startOfWord = true;
            }
            else
            {
                sb.Append(startOfWord ? c : MaskChar);
                startOfWord = false;
            }
        }

        return sb.ToString();
    }

    /// <summary>Replaces every letter and digit with '*', keeping separators.</summary>
    public static string MaskAll(string value)
    {
        var chars = value.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (char.IsLetterOrDigit(chars[i]))
            {
                chars[i] = MaskChar;
            }
        }

        return new string(chars);
    }

    private static string DigitsOnly(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (char.IsAsciiDigit(c))
            {
                sb.Append(c);
            }
            else if (!char.IsWhiteSpace(c) && c is not '-' and not '.')
            {
                return string.Empty;
            }
        }

        return sb.ToString();
    }
}
