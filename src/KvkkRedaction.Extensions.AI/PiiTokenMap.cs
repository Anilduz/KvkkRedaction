using System.Globalization;
using System.Text.RegularExpressions;
using KvkkRedaction.Scanning;

namespace KvkkRedaction.Extensions.AI;

/// <summary>
/// Maps personal data values to placeholders such as <c>[TCKN_1]</c> and back. One instance per request.
/// </summary>
public sealed partial class PiiTokenMap
{
    private readonly Dictionary<(TurkishPiiKind, string), string> _tokens = [];
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
    private readonly Dictionary<TurkishPiiKind, int> _counts = [];

    /// <summary>The longest placeholder this map can produce, used when buffering streamed text.</summary>
    internal const int MaxTokenLength = 24;

    /// <summary>True when nothing has been tokenized yet.</summary>
    public bool IsEmpty => _values.Count == 0;

    /// <summary>Number of distinct values per kind.</summary>
    public IReadOnlyDictionary<TurkishPiiKind, int> Counts => _counts;

    /// <summary>Returns the placeholder for a match, creating it on first use.</summary>
    public string GetToken(PiiMatch match)
    {
        var key = (match.Kind, match.NormalizedValue);
        if (_tokens.TryGetValue(key, out var token))
        {
            return token;
        }

        _counts.TryGetValue(match.Kind, out var n);
        n++;
        _counts[match.Kind] = n;
        token = "[" + Label(match.Kind) + "_" + n.ToString(CultureInfo.InvariantCulture) + "]";
        _tokens[key] = token;
        _values[token] = match.Value;
        return token;
    }

    /// <summary>Puts the original values back in place of known placeholders. Unknown placeholders are left alone.</summary>
    public string Restore(string text)
    {
        if (IsEmpty || text.IndexOf('[', StringComparison.Ordinal) < 0)
        {
            return text;
        }

        return TokenRegex().Replace(text, m => _values.TryGetValue(m.Value, out var v) ? v : m.Value);
    }

    internal static string Label(TurkishPiiKind kind) => kind switch
    {
        TurkishPiiKind.Tckn => "TCKN",
        TurkishPiiKind.Vkn => "VKN",
        TurkishPiiKind.Iban => "IBAN",
        TurkishPiiKind.Phone => "PHONE",
        TurkishPiiKind.Email => "EMAIL",
        TurkishPiiKind.Plate => "PLATE",
        _ => "PII",
    };

    [GeneratedRegex(@"\[(?:TCKN|VKN|IBAN|PHONE|EMAIL|PLATE|PII)_\d{1,6}\]", RegexOptions.CultureInvariant)]
    private static partial Regex TokenRegex();
}
