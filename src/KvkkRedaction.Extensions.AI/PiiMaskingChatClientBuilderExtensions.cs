using KvkkRedaction.Extensions.AI;

namespace Microsoft.Extensions.AI;

/// <summary>Adds <see cref="PiiMaskingChatClient"/> to a chat client pipeline.</summary>
public static class PiiMaskingChatClientBuilderExtensions
{
    /// <summary>
    /// Masks Turkish personal data in prompts before they reach the inner client.
    /// Add it first, so that it is the outermost layer: logging, OpenTelemetry, caching and the provider client
    /// that come after it only ever see masked prompts.
    /// </summary>
    public static ChatClientBuilder UseKvkkPiiMasking(this ChatClientBuilder builder, Action<PiiMaskingChatClientOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var options = new PiiMaskingChatClientOptions();
        configure?.Invoke(options);
        return builder.Use(inner => new PiiMaskingChatClient(inner, options));
    }
}
