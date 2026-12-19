using KvkkRedaction.Scanning;

namespace KvkkRedaction.Extensions.AI;

/// <summary>How personal data is replaced in outgoing prompts.</summary>
public enum PiiMaskingMode
{
    /// <summary>
    /// Values become placeholders such as <c>[TCKN_1]</c>. The same value gets the same placeholder within a call,
    /// and placeholders can be put back in the response (see <see cref="PiiMaskingChatClientOptions.RestoreInResponse"/>).
    /// </summary>
    Tokenize,

    /// <summary>Values are partially masked (<c>123******01</c>). Nothing can be restored.</summary>
    Mask,
}

/// <summary>Options for <see cref="PiiMaskingChatClient"/>.</summary>
public sealed class PiiMaskingChatClientOptions
{
    /// <summary>Defaults to <see cref="PiiMaskingMode.Tokenize"/>.</summary>
    public PiiMaskingMode Mode { get; set; } = PiiMaskingMode.Tokenize;

    /// <summary>
    /// When true (default) and <see cref="Mode"/> is <see cref="PiiMaskingMode.Tokenize"/>, placeholders in the
    /// model's answer are replaced with the original values before the response is returned to your code.
    /// The model never sees the original values.
    /// </summary>
    public bool RestoreInResponse { get; set; } = true;

    /// <summary>When true (default), <c>ChatOptions.Instructions</c> is scanned too.</summary>
    public bool MaskInstructions { get; set; } = true;

    /// <summary>The scanner to use. Defaults to <see cref="TurkishPiiScanner.Default"/>.</summary>
    public TurkishPiiScanner Scanner { get; set; } = TurkishPiiScanner.Default;

    /// <summary>
    /// Called once per request when something was masked, with the number of values per kind.
    /// Useful for audit logs and metrics. The values themselves are never passed.
    /// </summary>
    public Action<IReadOnlyDictionary<TurkishPiiKind, int>>? OnMasked { get; set; }
}
