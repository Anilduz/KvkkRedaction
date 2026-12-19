namespace KvkkRedaction.Scanning;

/// <summary>Which kinds the scanner looks for.</summary>
[Flags]
public enum PiiScanKinds
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>T.C. kimlik numarası.</summary>
    Tckn = 1,

    /// <summary>Vergi kimlik numarası.</summary>
    Vkn = 2,

    /// <summary>Turkish IBAN.</summary>
    Iban = 4,

    /// <summary>Turkish phone number.</summary>
    Phone = 8,

    /// <summary>E-mail address.</summary>
    Email = 16,

    /// <summary>License plate.</summary>
    Plate = 32,

    /// <summary>Everything above.</summary>
    All = Tckn | Vkn | Iban | Phone | Email | Plate,
}

/// <summary>Options for <see cref="TurkishPiiScanner"/>.</summary>
public sealed class TurkishPiiScannerOptions
{
    /// <summary>Kinds to look for. Defaults to <see cref="PiiScanKinds.All"/>.</summary>
    public PiiScanKinds Kinds { get; set; } = PiiScanKinds.All;

    /// <summary>
    /// When true (default), a 10-digit number is reported as a VKN only if its checksum is valid <em>and</em>
    /// a keyword such as "VKN", "vergi" or "tax" appears shortly before it. One in ten random 10-digit numbers
    /// passes the VKN checksum, so without context there would be too many false positives.
    /// </summary>
    public bool RequireVknContext { get; set; } = true;

    /// <summary>How many characters before a VKN candidate are searched for a keyword. Defaults to 40.</summary>
    public int VknContextWindow { get; set; } = 40;

    /// <summary>
    /// When true (default), a bare 10-digit number with a Turkish mobile operator prefix (50x, 53x, 54x, 55x, 56x)
    /// is reported as a phone number. Numbers with a +90/0 prefix or with separators are always checked.
    /// </summary>
    public bool DetectBareMobileNumbers { get; set; } = true;
}
