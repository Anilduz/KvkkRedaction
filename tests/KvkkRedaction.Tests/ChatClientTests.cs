using System.Runtime.CompilerServices;
using KvkkRedaction.Extensions.AI;
using KvkkRedaction.Testing;
using Microsoft.Extensions.AI;

namespace KvkkRedaction.Tests;

/// <summary>A fake model that records what it receives and answers with a fixed or echoed text.</summary>
internal sealed class RecordingChatClient(Func<string, string> answer, int chunkSize = 3) : IChatClient
{
    public List<ChatMessage> Received { get; } = [];

    public ChatOptions? ReceivedOptions { get; private set; }

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        Received.AddRange(messages);
        ReceivedOptions = options;
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer(LastUserText()))));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Received.AddRange(messages);
        ReceivedOptions = options;
        var text = answer(LastUserText());
        for (var i = 0; i < text.Length; i += chunkSize)
        {
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, text.Substring(i, Math.Min(chunkSize, text.Length - i)));
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }

    private string LastUserText() => Received.LastOrDefault(m => m.Role == ChatRole.User)?.Text ?? "";
}

public class ChatClientTests
{
    private readonly FakeTurkishData _fake = new(555);

    [Fact]
    public async Task Prompt_reaching_the_model_contains_placeholders_only()
    {
        var tckn = _fake.Tckn();
        var inner = new RecordingChatClient(_ => "ok");
        var client = new PiiMaskingChatClient(inner);

        await client.GetResponseAsync($"Müşteri {tckn} için 0532 000 00 34 numarasını ara, mail: deneme@example.com");

        var sent = inner.Received.Single().Text;
        Assert.DoesNotContain(tckn, sent);
        Assert.Contains("[TCKN_1]", sent);
        Assert.Contains("[PHONE_1]", sent);
        Assert.Contains("[EMAIL_1]", sent);
    }

    [Fact]
    public async Task Same_value_gets_the_same_token_across_messages()
    {
        var tckn = _fake.Tckn();
        var other = _fake.Tckn();
        var inner = new RecordingChatClient(_ => "ok");
        var client = new PiiMaskingChatClient(inner);

        await client.GetResponseAsync(
        [
            new ChatMessage(ChatRole.System, $"Kullanıcı {tckn}"),
            new ChatMessage(ChatRole.User, $"{tckn} ile {other} aynı kişi mi?"),
        ]);

        Assert.Equal("Kullanıcı [TCKN_1]", inner.Received[0].Text);
        Assert.Equal("[TCKN_1] ile [TCKN_2] aynı kişi mi?", inner.Received[1].Text);
    }

    [Fact]
    public async Task Tokens_in_the_answer_are_restored()
    {
        var tckn = _fake.Tckn();
        var client = new PiiMaskingChatClient(new RecordingChatClient(_ => "Kaydı bulunan kişi: [TCKN_1]."));

        var response = await client.GetResponseAsync($"{tckn} kim?");

        Assert.Equal($"Kaydı bulunan kişi: {tckn}.", response.Text);
    }

    [Fact]
    public async Task Restore_can_be_disabled()
    {
        var client = new PiiMaskingChatClient(
            new RecordingChatClient(_ => "Sonuç: [TCKN_1]"),
            new PiiMaskingChatClientOptions { RestoreInResponse = false });

        var response = await client.GetResponseAsync($"{_fake.Tckn()} kim?");

        Assert.Equal("Sonuç: [TCKN_1]", response.Text);
    }

    [Fact]
    public async Task Mask_mode_sends_partial_masks()
    {
        var tckn = _fake.Tckn();
        var inner = new RecordingChatClient(_ => "ok");
        var client = new PiiMaskingChatClient(inner, new PiiMaskingChatClientOptions { Mode = PiiMaskingMode.Mask });

        await client.GetResponseAsync($"TCKN {tckn}");

        Assert.Equal($"TCKN {tckn[..3]}******{tckn[9..]}", inner.Received.Single().Text);
    }

    [Fact]
    public async Task Callers_messages_are_not_modified()
    {
        var tckn = _fake.Tckn();
        var message = new ChatMessage(ChatRole.User, $"id {tckn}");
        var client = new PiiMaskingChatClient(new RecordingChatClient(_ => "ok"));

        await client.GetResponseAsync([message]);

        Assert.Equal($"id {tckn}", message.Text);
    }

    [Fact]
    public async Task Instructions_are_masked()
    {
        var iban = _fake.Iban();
        var inner = new RecordingChatClient(_ => "ok");
        var client = new PiiMaskingChatClient(inner);
        var options = new ChatOptions { Instructions = $"Varsayılan hesap {iban}" };

        await client.GetResponseAsync("merhaba", options);

        Assert.Equal("Varsayılan hesap [IBAN_1]", inner.ReceivedOptions!.Instructions);
        Assert.Equal($"Varsayılan hesap {iban}", options.Instructions);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public async Task Streaming_restores_tokens_split_across_chunks(int chunkSize)
    {
        var tckn = _fake.Tckn();
        var client = new PiiMaskingChatClient(new RecordingChatClient(_ => "Kişi [TCKN_1] ve [UNKNOWN] bitti [", chunkSize));

        var text = "";
        await foreach (var update in client.GetStreamingResponseAsync($"{tckn}?"))
        {
            text += update.Text;
        }

        Assert.Equal($"Kişi {tckn} ve [UNKNOWN] bitti [", text);
    }

    [Fact]
    public async Task OnMasked_reports_counts_but_not_values()
    {
        IReadOnlyDictionary<TurkishPiiKind, int>? report = null;
        var client = new PiiMaskingChatClient(
            new RecordingChatClient(_ => "ok"),
            new PiiMaskingChatClientOptions { OnMasked = r => report = r });

        await client.GetResponseAsync($"{_fake.Tckn()} {_fake.Tckn()} test@example.com");

        Assert.NotNull(report);
        Assert.Equal(2, report![TurkishPiiKind.Tckn]);
        Assert.Equal(1, report[TurkishPiiKind.Email]);
    }

    [Fact]
    public async Task Builder_extension_wires_the_middleware()
    {
        var tckn = _fake.Tckn();
        var inner = new RecordingChatClient(_ => "[TCKN_1]");
        using var client = new ChatClientBuilder(inner).UseKvkkPiiMasking().Build();

        var response = await client.GetResponseAsync(tckn);

        Assert.Equal("[TCKN_1]", inner.Received.Single().Text);
        Assert.Equal(tckn, response.Text);
    }

    [Fact]
    public async Task Text_without_pii_passes_through_unchanged()
    {
        var inner = new RecordingChatClient(_ => "[TCKN_1] literal");
        var client = new PiiMaskingChatClient(inner);
        var message = new ChatMessage(ChatRole.User, "Sipariş #20240512-000123 nerede?");

        var response = await client.GetResponseAsync([message]);

        Assert.Same(message, inner.Received.Single());
        Assert.Equal("[TCKN_1] literal", response.Text);
    }
}
