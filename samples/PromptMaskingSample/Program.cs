using System.Runtime.CompilerServices;
using KvkkRedaction.Extensions.AI;
using KvkkRedaction.Scanning;
using KvkkRedaction.Testing;
using Microsoft.Extensions.AI;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// Every value below is fake: numbers are random with valid checksums, e-mails use example.com.
var fake = new FakeTurkishData();
var tckn = fake.Tckn();
var iban = fake.Iban();
var phone = fake.MobilePhone();

var prompt =
    $"""
    Müşteri şikayeti özetle ve bir cevap taslağı yaz.
    Müşteri: Deneme Kullanıcı, TCKN {tckn}, tel {phone}, e-posta deneme.kullanici@example.com.
    İade yapılacak IBAN: {iban}. Sipariş no: 20261219-000417, tutar 1.249,90 TL.
    """;

Console.WriteLine("=== 1. Free-text scanner ===");
Console.WriteLine(TurkishPiiScanner.Default.Mask(prompt));

Console.WriteLine();
Console.WriteLine("=== 2. Chat client middleware (tokenize + restore) ===");

// EchoModel stands in for OpenAI, Azure OpenAI, Ollama, ... Any IChatClient works the same way.
var model = new EchoModel();
using var client = new ChatClientBuilder(model)
    .UseKvkkPiiMasking(o => o.OnMasked = counts =>
        Console.WriteLine("[audit] masked: " + string.Join(", ", counts.Select(c => $"{c.Key}={c.Value}"))))
    .Build();

var response = await client.GetResponseAsync(prompt);

Console.WriteLine("--- what the model received ---");
Console.WriteLine(model.LastPrompt);
Console.WriteLine("--- what the model answered ---");
Console.WriteLine(model.LastAnswer);
Console.WriteLine("--- what your code gets back ---");
Console.WriteLine(response.Text);

Console.WriteLine();
Console.WriteLine("=== 3. Streaming ===");
await foreach (var update in client.GetStreamingResponseAsync(prompt))
{
    Console.Write(update.Text);
}

Console.WriteLine();

/// <summary>A pretend model that writes a reply using whatever placeholders it was given.</summary>
internal sealed class EchoModel : IChatClient
{
    public string LastPrompt { get; private set; } = "";

    public string LastAnswer { get; private set; } = "";

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        LastPrompt = string.Join("\n", messages.Select(m => m.Text));
        LastAnswer = "Sayın müşterimiz, [TCKN_1] kimlik numaralı kaydınız için iade [IBAN_1] hesabına yapılacaktır. " +
                     "Gerekirse [PHONE_1] numarasından size ulaşacağız.";
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, LastAnswer)));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        var text = response.Text;
        for (var i = 0; i < text.Length; i += 4)
        {
            await Task.Delay(5, cancellationToken);
            yield return new ChatResponseUpdate(ChatRole.Assistant, text.Substring(i, Math.Min(4, text.Length - i)));
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
