using System.Runtime.CompilerServices;
using System.Text;
using KvkkRedaction.Masking;
using Microsoft.Extensions.AI;

namespace KvkkRedaction.Extensions.AI;

/// <summary>
/// A chat client middleware that removes Turkish personal data from prompts before they leave your process,
/// and optionally puts the original values back into the answer.
/// </summary>
/// <remarks>
/// Only <see cref="TextContent"/> parts and <see cref="ChatOptions.Instructions"/> are scanned. Images, files,
/// tool calls and tool results are passed through unchanged.
/// </remarks>
public sealed class PiiMaskingChatClient : DelegatingChatClient
{
    private readonly PiiMaskingChatClientOptions _options;

    /// <summary>Wraps <paramref name="innerClient"/>.</summary>
    public PiiMaskingChatClient(IChatClient innerClient, PiiMaskingChatClientOptions? options = null)
        : base(innerClient)
    {
        _options = options ?? new PiiMaskingChatClientOptions();
    }

    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var map = new PiiTokenMap();
        var (maskedMessages, maskedOptions) = Prepare(messages, options, map);
        var response = await base.GetResponseAsync(maskedMessages, maskedOptions, cancellationToken).ConfigureAwait(false);

        if (ShouldRestore(map))
        {
            foreach (var message in response.Messages)
            {
                foreach (var content in message.Contents)
                {
                    if (content is TextContent text && text.Text is not null)
                    {
                        text.Text = map.Restore(text.Text);
                    }
                }
            }
        }

        return response;
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var map = new PiiTokenMap();
        var (maskedMessages, maskedOptions) = Prepare(messages, options, map);
        var restore = ShouldRestore(map);
        var pending = new StringBuilder();
        ChatResponseUpdate? lastUpdate = null;

        await foreach (var update in base.GetStreamingResponseAsync(maskedMessages, maskedOptions, cancellationToken).ConfigureAwait(false))
        {
            if (restore)
            {
                foreach (var content in update.Contents)
                {
                    if (content is TextContent text && text.Text is not null)
                    {
                        // A placeholder may be split across chunks ("[TC" + "KN_1]"), so hold back a possible prefix.
                        pending.Append(text.Text);
                        var buffered = pending.ToString();
                        var cut = SafeCut(buffered);
                        text.Text = map.Restore(buffered[..cut]);
                        pending.Clear().Append(buffered, cut, buffered.Length - cut);
                    }
                }

                lastUpdate = update;
            }

            yield return update;
        }

        if (pending.Length > 0)
        {
            yield return new ChatResponseUpdate(ChatRole.Assistant, map.Restore(pending.ToString()))
            {
                ResponseId = lastUpdate?.ResponseId,
                MessageId = lastUpdate?.MessageId,
                ConversationId = lastUpdate?.ConversationId,
            };
        }
    }

    private bool ShouldRestore(PiiTokenMap map) =>
        _options.Mode == PiiMaskingMode.Tokenize && _options.RestoreInResponse && !map.IsEmpty;

    private (IEnumerable<ChatMessage> Messages, ChatOptions? Options) Prepare(
        IEnumerable<ChatMessage> messages, ChatOptions? options, PiiTokenMap map)
    {
        ArgumentNullException.ThrowIfNull(messages);
        var total = new Dictionary<TurkishPiiKind, int>();
        var result = new List<ChatMessage>();

        foreach (var message in messages)
        {
            result.Add(MaskMessage(message, map, total));
        }

        var maskedOptions = options;
        if (_options.MaskInstructions && options?.Instructions is { Length: > 0 } instructions)
        {
            var masked = MaskText(instructions, map, total);
            if (!ReferenceEquals(masked, instructions))
            {
                maskedOptions = options.Clone();
                maskedOptions.Instructions = masked;
            }
        }

        if (total.Count > 0)
        {
            _options.OnMasked?.Invoke(total);
        }

        return (result, maskedOptions);
    }

    private ChatMessage MaskMessage(ChatMessage message, PiiTokenMap map, Dictionary<TurkishPiiKind, int> total)
    {
        List<AIContent>? contents = null;
        for (var i = 0; i < message.Contents.Count; i++)
        {
            var content = message.Contents[i];
            if (content is TextContent { Text: { Length: > 0 } text } textContent)
            {
                var masked = MaskText(text, map, total);
                if (!ReferenceEquals(masked, text))
                {
                    contents ??= [.. message.Contents];
                    contents[i] = new TextContent(masked)
                    {
                        AdditionalProperties = textContent.AdditionalProperties,
                        Annotations = textContent.Annotations,
                    };
                }
            }
        }

        if (contents is null)
        {
            return message;
        }

        var clone = message.Clone();
        clone.Contents = contents;
        return clone;
    }

    private string MaskText(string text, PiiTokenMap map, Dictionary<TurkishPiiKind, int> total)
    {
        var matches = _options.Scanner.Find(text);
        if (matches.Count == 0)
        {
            return text;
        }

        foreach (var m in matches)
        {
            total.TryGetValue(m.Kind, out var n);
            total[m.Kind] = n + 1;
        }

        return _options.Mode == PiiMaskingMode.Mask
            ? _options.Scanner.Replace(text, static m => TurkishPiiMasker.Mask(m.Kind, m.Value))
            : _options.Scanner.Replace(text, map.GetToken);
    }

    internal static int SafeCut(string text)
    {
        var open = text.LastIndexOf('[');
        if (open < 0 || text.IndexOf(']', open) >= 0 || text.Length - open > PiiTokenMap.MaxTokenLength)
        {
            return text.Length;
        }

        return open;
    }
}
