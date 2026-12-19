using System.Text;
using System.Text.RegularExpressions;
using KvkkRedaction.Masking;
using KvkkRedaction.Validation;

namespace KvkkRedaction.Scanning;

/// <summary>
/// Finds Turkish personal data in free text (log lines, exception messages, LLM prompts) and masks or replaces it.
/// Regular expressions find candidates; validators (TCKN/VKN checksum, IBAN mod-97, phone and plate rules)
/// decide which candidates are reported, which keeps order numbers, timestamps and amounts untouched.
/// </summary>
/// <remarks>Thread-safe. Addresses, names and dates of birth are not detected in free text.</remarks>
public sealed partial class TurkishPiiScanner
{
    private static readonly string[] VknKeywords = ["vkn", "v.k.n", "vergi", "tax id", "taxid", "tax no", "tax number", "tax_id"];

    private static readonly HashSet<string> PlateLetterStopList = new(StringComparer.Ordinal)
    {
        "KB", "MB", "GB", "TB", "PB", "KG", "KM", "CM", "MM", "MS", "SN", "DK", "TL", "USD", "EUR", "TRY", "GBP", "CHF",
        "HZ", "MHZ", "GHZ", "RPM", "FPS", "DPI", "PPM", "KW", "KWH", "MAH", "AM", "PM", "UTC", "GMT", "TSI", "AD", "ADT",
    };

    private readonly TurkishPiiScannerOptions _options;

    /// <summary>Creates a scanner. Options are copied; later changes have no effect.</summary>
    public TurkishPiiScanner(TurkishPiiScannerOptions? options = null)
    {
        var o = options ?? new TurkishPiiScannerOptions();
        _options = new TurkishPiiScannerOptions
        {
            Kinds = o.Kinds,
            RequireVknContext = o.RequireVknContext,
            VknContextWindow = o.VknContextWindow,
            DetectBareMobileNumbers = o.DetectBareMobileNumbers,
        };
    }

    /// <summary>A shared scanner with default options.</summary>
    public static TurkishPiiScanner Default { get; } = new();

    /// <summary>Returns the personal data values in <paramref name="text"/>, ordered by position, without overlaps.</summary>
    public IReadOnlyList<PiiMatch> Find(string? text)
    {
        if (string.IsNullOrEmpty(text) || !MayContainPii(text))
        {
            return [];
        }

        var accepted = new List<PiiMatch>();
        var kinds = _options.Kinds;

        // Order matters: earlier detectors win when matches overlap.
        if (kinds.HasFlag(PiiScanKinds.Email))
        {
            Collect(accepted, EmailRegex().Matches(text), TurkishPiiKind.Email, text);
        }

        if (kinds.HasFlag(PiiScanKinds.Iban))
        {
            Collect(accepted, IbanRegex().Matches(text), TurkishPiiKind.Iban, text);
        }

        if (kinds.HasFlag(PiiScanKinds.Tckn))
        {
            Collect(accepted, TcknRegex().Matches(text), TurkishPiiKind.Tckn, text);
        }

        if (kinds.HasFlag(PiiScanKinds.Vkn))
        {
            Collect(accepted, VknRegex().Matches(text), TurkishPiiKind.Vkn, text);
        }

        if (kinds.HasFlag(PiiScanKinds.Phone))
        {
            Collect(accepted, PhoneRegex().Matches(text), TurkishPiiKind.Phone, text);
        }

        if (kinds.HasFlag(PiiScanKinds.Plate))
        {
            Collect(accepted, PlateRegex().Matches(text), TurkishPiiKind.Plate, text);
        }

        accepted.Sort((a, b) => a.Index.CompareTo(b.Index));
        return accepted;
    }

    /// <summary>Returns true when <paramref name="text"/> contains at least one personal data value.</summary>
    public bool ContainsPii(string? text) => Find(text).Count > 0;

    /// <summary>Replaces each value with its partial mask, e.g. <c>123******01</c>.</summary>
    public string Mask(string? text) => Replace(text, static m => TurkishPiiMasker.Mask(m.Kind, m.Value));

    /// <summary>Replaces each value with the result of <paramref name="replacement"/>.</summary>
    public string Replace(string? text, Func<PiiMatch, string> replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        var matches = Find(text);
        if (matches.Count == 0)
        {
            return text;
        }

        var sb = new StringBuilder(text.Length);
        var last = 0;
        foreach (var m in matches)
        {
            sb.Append(text, last, m.Index - last);
            sb.Append(replacement(m));
            last = m.End;
        }

        sb.Append(text, last, text.Length - last);
        return sb.ToString();
    }

    private void Collect(List<PiiMatch> accepted, MatchCollection matches, TurkishPiiKind kind, string text)
    {
        foreach (Match match in matches)
        {
            var value = match.Value;
            var normalized = Validate(kind, match, text);
            if (normalized is null || Overlaps(accepted, match.Index, match.Length))
            {
                continue;
            }

            accepted.Add(new PiiMatch(kind, match.Index, match.Length, value, normalized));
        }
    }

    private string? Validate(TurkishPiiKind kind, Match match, string text)
    {
        var value = match.Value;
        switch (kind)
        {
            case TurkishPiiKind.Email:
                return EmailAddress.IsValid(value) ? value.ToLowerInvariant() : null;

            case TurkishPiiKind.Iban:
                return TrIban.IsValid(value) ? TrIban.Normalize(value) : null;

            case TurkishPiiKind.Tckn:
                return Tckn.IsValid(value) ? value : null;

            case TurkishPiiKind.Vkn:
                if (!Vkn.IsValid(value))
                {
                    return null;
                }

                return !_options.RequireVknContext || HasVknContext(text, match.Index) ? value : null;

            case TurkishPiiKind.Phone:
                if (!TrPhone.TryNormalize(value, out var phone))
                {
                    return null;
                }

                if (IsBareDigitRun(value) && phone.Type != TrPhoneType.Mobile && value.Length is 10 or 12)
                {
                    // A bare 10-digit (or 90-prefixed 12-digit) run is only treated as a phone number when it is a mobile number.
                    return null;
                }

                if (IsBareDigitRun(value) && value.Length is 10 or 12)
                {
                    var operatorDigit = phone.NationalNumber[1];
                    if (!_options.DetectBareMobileNumbers || operatorDigit is not ('0' or '3' or '4' or '5' or '6'))
                    {
                        return null;
                    }
                }

                return phone.E164;

            case TurkishPiiKind.Plate:
                if (PlateLetterStopList.Contains(match.Groups["letters"].Value))
                {
                    return null;
                }

                return TrPlate.TryParse(value, out var plate) ? plate.Compact : null;

            default:
                return null;
        }
    }

    private static bool IsBareDigitRun(string value)
    {
        foreach (var c in value)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }
        }

        return true;
    }

    private bool HasVknContext(string text, int index)
    {
        var start = Math.Max(0, index - _options.VknContextWindow);
        var window = text.AsSpan(start, index - start);
        foreach (var keyword in VknKeywords)
        {
            if (window.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        // "Vergi" may be written with a dotted capital İ in Turkish text, e.g. "VERGİ".
        return window.Contains("VERGİ", StringComparison.Ordinal);
    }

    private static bool Overlaps(List<PiiMatch> accepted, int index, int length)
    {
        var end = index + length;
        foreach (var m in accepted)
        {
            if (index < m.End && m.Index < end)
            {
                return true;
            }
        }

        return false;
    }

    // Cheap pre-check: every supported kind contains at least two digits or an '@'.
    private static bool MayContainPii(string text)
    {
        var digits = 0;
        foreach (var c in text)
        {
            if (c == '@' || (char.IsAsciiDigit(c) && ++digits >= 2))
            {
                return true;
            }
        }

        return false;
    }

    [GeneratedRegex(@"(?<![\w.%+-])[A-Za-z0-9._%+-]{1,64}@[A-Za-z0-9-]{1,63}(?:\.[A-Za-z0-9-]{1,63})*\.[A-Za-z]{2,24}(?![\w-])", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?<![\p{L}\p{N}_])[Tt][Rr]\d{2}(?:[ \u00A0-]?\d){22}(?![\p{N}_])", RegexOptions.CultureInvariant)]
    private static partial Regex IbanRegex();

    [GeneratedRegex(@"(?<![\p{L}\p{N}_.,/-])[1-9]\d{10}(?![\p{L}\p{N}_]|[.,]\d)", RegexOptions.CultureInvariant)]
    private static partial Regex TcknRegex();

    [GeneratedRegex(@"(?<![\p{L}\p{N}_.,/-])\d{10}(?![\p{L}\p{N}_]|[.,]\d)", RegexOptions.CultureInvariant)]
    private static partial Regex VknRegex();

    [GeneratedRegex(@"(?<![\p{L}\p{N}_+./-])(?:(?:\+|00)?90[ .-]?|0[ .-]?)?(?:\(0?\d{3}\)|\d{3})[ .-]?\d{3}[ .-]?\d{2}[ .-]?\d{2}(?![\p{L}\p{N}_]|[.:/-]\d)", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"(?<![\p{L}\p{N}_.,:/-])(?:0[1-9]|[1-7]\d|8[01])[ ]?(?<letters>[A-Z]{1,3})[ ]?\d{2,4}(?![\p{L}\p{N}_]|[.,:]\d)", RegexOptions.CultureInvariant)]
    private static partial Regex PlateRegex();
}
