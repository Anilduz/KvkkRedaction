namespace KvkkRedaction.Scanning;

/// <summary>A personal data value found by <see cref="TurkishPiiScanner"/>.</summary>
/// <param name="Kind">The kind of value.</param>
/// <param name="Index">Start index in the scanned text.</param>
/// <param name="Length">Length in the scanned text.</param>
/// <param name="Value">The text as it appears in the input.</param>
/// <param name="NormalizedValue">A canonical form (digits only, E.164 phone, compact IBAN, lower-case e-mail, ...).</param>
public readonly record struct PiiMatch(TurkishPiiKind Kind, int Index, int Length, string Value, string NormalizedValue)
{
    /// <summary>Index just after the match.</summary>
    public int End => Index + Length;
}
