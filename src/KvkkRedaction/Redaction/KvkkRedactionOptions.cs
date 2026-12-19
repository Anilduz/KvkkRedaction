namespace KvkkRedaction.Redaction;

/// <summary>How a classified value is redacted.</summary>
public enum RedactionMode
{
    /// <summary>Partial masking, e.g. <c>123******01</c>.</summary>
    Mask,

    /// <summary>The value is removed completely (empty string).</summary>
    Erase,

    /// <summary>
    /// The value is replaced with a keyed HMAC-SHA256 pseudonym such as <c>tckn:9f2c4e1a7b3d5c60</c>.
    /// The same input and key always give the same pseudonym, so you can still correlate log lines.
    /// </summary>
    Pseudonymize,
}

/// <summary>Options for the redactors registered by <c>AddKvkkRedaction</c>.</summary>
public sealed class KvkkRedactionOptions
{
    /// <summary>Minimum HMAC key length in bytes.</summary>
    public const int MinimumKeyLength = 32;

    /// <summary>The mode used when <see cref="Modes"/> has no entry for a kind. Defaults to <see cref="RedactionMode.Mask"/>.</summary>
    public RedactionMode DefaultMode { get; set; } = RedactionMode.Mask;

    /// <summary>Per-kind overrides, e.g. <c>Modes[TurkishPiiKind.Tckn] = RedactionMode.Pseudonymize</c>.</summary>
    public Dictionary<TurkishPiiKind, RedactionMode> Modes { get; set; } = [];

    /// <summary>
    /// Base64-encoded HMAC key, at least 32 bytes. Required only when a kind uses <see cref="RedactionMode.Pseudonymize"/>.
    /// Load it from configuration or a secret store; never commit a real key to source control.
    /// </summary>
    public string? HmacKey { get; set; }

    /// <summary>Number of hex characters of the HMAC kept in the pseudonym. Defaults to 16 (64 bits).</summary>
    public int PseudonymLength { get; set; } = 16;

    /// <summary>
    /// When true (default), a trailing <c>:PropertyName</c> added by the logging infrastructure
    /// (<c>LoggerRedactionOptions.ApplyDiscriminator</c>) is removed before masking, so masks keep their format and
    /// pseudonyms stay the same whichever property the value was logged under. Set it to false to keep the
    /// discriminator, which makes pseudonyms differ per property name.
    /// </summary>
    public bool StripLoggingDiscriminator { get; set; } = true;

    /// <summary>Returns the effective mode for <paramref name="kind"/>.</summary>
    public RedactionMode GetMode(TurkishPiiKind kind) =>
        Modes.TryGetValue(kind, out var mode) ? mode : DefaultMode;

    internal bool UsesPseudonymization =>
        DefaultMode == RedactionMode.Pseudonymize || Modes.Values.Any(m => m == RedactionMode.Pseudonymize);

    internal string? Validate()
    {
        if (PseudonymLength is < 8 or > 64)
        {
            return "PseudonymLength must be between 8 and 64.";
        }

        if (!UsesPseudonymization)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(HmacKey))
        {
            return "HmacKey is required when a kind uses RedactionMode.Pseudonymize.";
        }

        try
        {
            if (Convert.FromBase64String(HmacKey).Length < MinimumKeyLength)
            {
                return $"HmacKey must decode to at least {MinimumKeyLength} bytes.";
            }
        }
        catch (FormatException)
        {
            return "HmacKey must be a base64 string.";
        }

        return null;
    }
}
