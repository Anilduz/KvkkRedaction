# KvkkRedaction

Turkish personal data classification and redaction for .NET. It covers T.C. kimlik no, VKN, TR IBAN, phone, e-mail and license plate, and plugs into `Microsoft.Extensions.Compliance`, `ILogger` and `Microsoft.Extensions.AI`.

**[Türkçe açıklama aşağıda ↓](#türkçe)**

| Package | What it does |
|---|---|
| `KvkkRedaction` | Data classifications and attributes (`[Tckn]`, `[TrIban]`, ...), validators with the real checksum algorithms, mask/erase/HMAC redactors for `AddRedaction`, and `TurkishPiiScanner` for free text |
| `KvkkRedaction.Extensions.AI` | `IChatClient` middleware that replaces personal data in prompts with placeholders before they reach the model, and can put the values back in the answer |

Targets `net8.0` and `net10.0`.

## Why

Under KVKK (Law No. 6698) a T.C. kimlik no in a log file is still personal data. So is one sitting in an Application Insights trace, an exception message or a prompt you sent to an LLM provider. The usual leaks are boring ones:

- a DTO logged with `{@Customer}` or `[LogProperties]`,
- `DbUpdateException: duplicate key ... = '1xxxxxxxxxx'`,
- "summarize this complaint" prompts that carry the customer's TCKN, IBAN and phone number to a third-party API.

Microsoft already ships the plumbing for this (`Microsoft.Extensions.Compliance.Redaction` and the logging source generator). What it does not ship is a Turkish taxonomy, validators or masks. This library adds those.

## Quick start: logging

```bash
dotnet add package KvkkRedaction
dotnet add package Microsoft.Extensions.Telemetry               # EnableRedaction()
dotnet add package Microsoft.Extensions.Telemetry.Abstractions  # [LogProperties]
```

```csharp
builder.Logging.EnableRedaction();
builder.Services.AddRedaction(r => r.AddKvkkRedaction(builder.Configuration.GetSection("KvkkRedaction")));

public sealed class CustomerDto
{
    public int Id { get; set; }
    [PersonName] public string FullName { get; set; } = "";
    [Tckn] public string NationalId { get; set; } = "";
    [TrIban] public string? Iban { get; set; }
    [TrPhone] public string Phone { get; set; } = "";
    [EmailPii] public string Email { get; set; } = "";
    [TrPlate] public string? Plate { get; set; }
    [PostalAddress] public string? Address { get; set; }
    [HealthData] public string? HealthNote { get; set; }   // special category: always erased
}

internal static partial class Log
{
    [LoggerMessage(LogLevel.Information, "Customer created")]
    public static partial void CustomerCreated(ILogger logger, [LogProperties] CustomerDto customer);
}
```

The structured log entry then looks like this (from `samples/WebApiSample`, fake data):

```json
"customer.NationalId": "399******08",
"customer.Iban": "TR26 **** **** **** **** **77 10",
"customer.Phone": "+90 5** *** ** 33",
"customer.Email": "d***@example.com",
"customer.Plate": "41 *** ***",
"customer.FullName": "D***** K********",
"customer.Address": "",
"customer.City": "İstanbul"
```

Configuration:

```json
"KvkkRedaction": {
  "DefaultMode": "Mask",
  "Modes": { "Address": "Erase", "Tckn": "Pseudonymize" },
  "HmacKey": "<base64, at least 32 bytes, from a secret store>"
}
```

## Quick start: LLM prompts

```bash
dotnet add package KvkkRedaction.Extensions.AI
```

```csharp
IChatClient client = new ChatClientBuilder(providerClient)
    .UseKvkkPiiMasking()          // add it first so logging/caching/telemetry after it only see masked text
    .UseOpenTelemetry()
    .Build();

var answer = await client.GetResponseAsync($"TCKN {tckn} olan müşterinin iadesini {iban} hesabına yap.");
```

What the model receives:

```
TCKN [TCKN_1] olan müşterinin iadesini [IBAN_1] hesabına yap.
```

If the model answers with `[TCKN_1]` or `[IBAN_1]`, the middleware swaps the original values back in before your code sees the response, streaming included, even when a placeholder is split across chunks. Set `Mode = PiiMaskingMode.Mask` to send `145******80` style masks instead. `OnMasked` gives you per-kind counts for audit logs. You never get the values themselves.

## Quick start: free text

```csharp
var safe = TurkishPiiScanner.Default.Mask(exception.Message);
// "Duplicate key: Customers.NationalId = '399******08'"
```

Candidates are found with regular expressions and then **validated**. An 11-digit order number that fails the TCKN checksum stays as it is. The same goes for timestamps, amounts like `1.234.567,89`, IP addresses, GUIDs and `10 GB 512` style text. Each of these cases has a test.

## Taxonomy

| Classification | Attribute | Validator | Default mask |
|---|---|---|---|
| `TurkishPii:Tckn` | `[Tckn]` | 11 digits, first ≠ 0, 10th/11th digit rules | `123******01` |
| `TurkishPii:Vkn` | `[Vkn]` | 10 digits, GİB checksum | `12******90` |
| `TurkishPii:Iban` | `[TrIban]` | `TR`, length 26, ISO 13616 mod-97 | `TR12 **** **** **** **** **12 34` |
| `TurkishPii:Phone` | `[TrPhone]` | +90 / 0090 / 90 / 0 prefixes, mobile 5xx, landline 2xx–4xx, 850 | `+90 5** *** ** 34` |
| `TurkishPii:Email` | `[EmailPii]` | basic syntax | `a***@example.com` |
| `TurkishPii:Plate` | `[TrPlate]` | province 01–81, 1–3 letters, digit count rules | `34 *** ***` |
| `TurkishPii:Address` | `[PostalAddress]` | none | `***` |
| `TurkishPii:DateOfBirth` | `[DateOfBirth]` | none | `***` |
| `TurkishPii:PersonName` | `[PersonName]` | none | `A*** Y*****` |
| `KvkkSpecialCategory:*` | `[HealthData]`, `[ReligionData]`, `[BiometricData]`, `[GeneticData]`, `[EthnicityData]`, `[PoliticalOpinionData]`, `[PhilosophicalBeliefData]`, `[AppearanceData]`, `[MembershipData]`, `[SexualLifeData]`, `[CriminalRecordData]` | none | always erased |

The special categories follow KVKK article 6. They are only markers: the library never generates such data, and its redactor ignores the configured mode and always erases.

## Redaction modes

| Mode | Output | Use it when |
|---|---|---|
| `Mask` (default) | partial mask as above | support staff need to match the last digits against a record |
| `Erase` | empty string | you do not need the value at all |
| `Pseudonymize` | `tckn:9f2c4e1a7b3d5c60` (HMAC-SHA256, 16 hex chars by default) | you need to correlate log lines for the same person without storing the value |

Values are normalized before hashing, so `0532 000 00 34` and `+90 (532) 000-00-34` give the same pseudonym. The key comes from configuration (`HmacKey`, base64, at least 32 bytes). There is no default key. If you rotate the key, pseudonyms change.

`Microsoft.Extensions.Telemetry` appends `:PropertyName` to values before redaction by default (`LoggerRedactionOptions.ApplyDiscriminator`). The KVKK redactors strip that suffix so masks keep their format and pseudonyms match across properties. Set `StripLoggingDiscriminator = false` if you want per-property pseudonyms.

## Validators

```csharp
Tckn.IsValid("...");                          // checksum
Vkn.IsValid("...");
TrIban.IsValid("TR.. .... ...");              // spaces allowed
TrPhone.TryNormalize("(0532) 000-00-34", out var p); // p.E164 == "+905320000034", p.Type == Mobile
TrPlate.TryParse("34 ABC 123", out var plate);
```

For tests and demos, `FakeTurkishData` generates random values with valid checksums, so no real person's number has to go into your repository:

```csharp
var fake = new FakeTurkishData(seed: 42);
fake.Tckn(); fake.Vkn(); fake.Iban(); fake.MobilePhone(); fake.Plate(); fake.Email();
```

## Limitations

- Names, addresses and dates of birth are only handled when the property is classified. The free-text scanner does not try to find them.
- A 10-digit VKN in free text is only reported when a keyword (`VKN`, `vergi`, `tax`) appears within 40 characters before it, because one in ten random 10-digit numbers passes the checksum. You can turn this off with `RequireVknContext = false`.
- A bare 10-digit number is treated as a phone number only if it looks like a mobile number (50x, 53x, 54x, 55x, 56x). Numbers with a `0`/`+90` prefix or separators are always checked.
- Foreign IBANs, foreign phone numbers, YKN (foreigner ID) context, diplomatic or military plates are not covered.
- The chat middleware scans `TextContent` and `ChatOptions.Instructions`. Images, files, tool calls and tool results pass through unchanged. If a model rewrites a placeholder (e.g. drops the brackets), that placeholder will not be restored.
- Masking reduces exposure. It does not make data anonymous: a masked TCKN plus a name and a city can still identify a person.

Benchmarks (`benchmarks/`, BenchmarkDotNet short run, .NET 10, Linux x64): a 100-character log line without personal data is masked in about 2.5 µs, a line with four values in about 4.4 µs.

## Not legal advice

This library is a technical tool. It does not make you KVKK compliant, and nothing here is legal advice. Talk to a lawyer about what you need to process, keep and delete.

---

## Türkçe

**KvkkRedaction**, .NET uygulamalarında Türkiye'ye özgü kişisel verileri (T.C. kimlik no, VKN, IBAN, telefon, e-posta, plaka) sınıflandıran, doğrulayan ve loglara ya da yapay zekâ modellerine gitmeden önce maskeleyen bir kütüphanedir. Microsoft'un `Microsoft.Extensions.Compliance` altyapısının üzerine kuruludur.

### Neden?

KVKK'ya göre log dosyasındaki bir T.C. kimlik numarası da kişisel veridir. Application Insights'taki bir kayıtta, bir hata mesajında ya da bir LLM sağlayıcısına gönderilen prompt'ta duran numara için de durum aynıdır. Sızıntılar çoğu zaman sıradan yerlerden olur:

- `[LogProperties]` ile ya da `{@Customer}` şeklinde loglanan bir DTO,
- `DbUpdateException: duplicate key ... = '1xxxxxxxxxx'` gibi hata mesajları,
- "Şu şikâyeti özetle" diye gönderilen ve içinde müşterinin TCKN'si, IBAN'ı, telefonu olan prompt'lar.

Microsoft bunun altyapısını veriyor: redaction paketi ve logging source generator. Ama Türkçe bir sınıflandırma, doğrulayıcılar ve maskeler yok. Bu kütüphane o eksiği kapatıyor.

### Neler var?

- **Sınıflandırma ve attribute'lar:** `[Tckn]`, `[Vkn]`, `[TrIban]`, `[TrPhone]`, `[EmailPii]`, `[TrPlate]`, `[PostalAddress]`, `[DateOfBirth]`, `[PersonName]`. KVKK 6. maddedeki özel nitelikli veriler için de `[HealthData]`, `[ReligionData]`, `[BiometricData]`, `[GeneticData]` ve diğerleri var. Özel nitelikli veriler her zaman tamamen silinir.
- **Gerçek algoritmalarla doğrulama:** TCKN (11 hane, ilk hane 0 olamaz, 10. ve 11. hane kuralları), VKN (GİB algoritması), IBAN (TR, 26 karakter, mod-97), telefon (+90, 0090, 90, 0 önekleri, boşluk/tire/parantez), plaka (01–81 il kodu, harf/rakam sayısı kuralları).
- **Üç mod:** maskeleme (`123******01`), tamamen silme ve HMAC ile takma ad üretme (`tckn:9f2c4e1a7b3d5c60`). HMAC anahtarı yapılandırmadan okunur. Kodda varsayılan bir anahtar yoktur.
- **Serbest metin tarayıcı:** `TurkishPiiScanner.Default.Mask(metin)`. Hata mesajlarını, log satırlarını, prompt'ları tarar. Bulduğu her adayı doğrulayıcıdan geçirir. Bu yüzden checksum'ı tutmayan 11 haneli bir sipariş numarası, tarih, tutar ya da IP adresi maskelenmez.
- **LLM ara katmanı:** `UseKvkkPiiMasking()` prompt'taki verileri `[TCKN_1]`, `[IBAN_1]` gibi yer tutucularla değiştirir, model bunları görür. Model cevabında yer tutucuyu kullanırsa, cevap sizin kodunuza ulaşmadan gerçek değer geri konur. Streaming de desteklenir.

### Hızlı başlangıç

```csharp
// Program.cs
builder.Logging.EnableRedaction();
builder.Services.AddRedaction(r => r.AddKvkkRedaction(builder.Configuration.GetSection("KvkkRedaction")));

// Model
public sealed class MusteriDto
{
    [PersonName] public string AdSoyad { get; set; } = "";
    [Tckn] public string TcKimlikNo { get; set; } = "";
    [TrPhone] public string Telefon { get; set; } = "";
    [EmailPii] public string Eposta { get; set; } = "";
}

// Log
[LoggerMessage(LogLevel.Information, "Müşteri oluşturuldu")]
public static partial void MusteriOlusturuldu(ILogger logger, [LogProperties] MusteriDto musteri);
```

```json
// appsettings.json
"KvkkRedaction": {
  "DefaultMode": "Mask",
  "Modes": { "Address": "Erase" }
}
```

LLM için:

```csharp
IChatClient client = new ChatClientBuilder(saglayiciClient)
    .UseKvkkPiiMasking()   // ilk sıraya koyun; sonraki katmanlar (log, cache, telemetri) yalnızca maskeli metni görür
    .Build();
```

### Maske formatları

| Veri | Örnek çıktı |
|---|---|
| TCKN | `123******01` |
| VKN | `12******90` |
| IBAN | `TR12 **** **** **** **** **12 34` |
| Telefon | `+90 5** *** ** 34` |
| E-posta | `a***@example.com` |
| Plaka | `34 *** ***` |
| Ad soyad | `A*** Y*****` |
| Adres, doğum tarihi | `***` |
| Özel nitelikli veri | (boş) |

### Örnekler

- `samples/WebApiSample`: ASP.NET Core minimal API. `GET /demo` sahte bir müşteri üretip loglar. Konsolda maskelenmiş JSON log'u görürsünüz.
- `samples/PromptMaskingSample`: Konsol uygulaması. Prompt'un modele nasıl gittiğini, modelin ne cevap verdiğini ve kodunuza ne döndüğünü yan yana gösterir.

Örneklerdeki ve testlerdeki bütün numaralar `FakeTurkishData` ile çalışma anında rastgele üretilir. Checksum'ları geçerlidir ama hiçbiri koda yazılmamıştır. E-postalar `example.com` alan adını, isimler "Deneme Kullanıcı" gibi açıkça uydurma değerleri kullanır.

### Sınırlamalar

- Ad, adres ve doğum tarihi yalnızca attribute ile işaretlenmiş alanlarda maskelenir. Serbest metinde aranmaz.
- Serbest metinde 10 haneli bir VKN, ancak hemen önünde "VKN", "vergi" ya da "tax" gibi bir anahtar kelime varsa yakalanır. Rastgele her on sayıdan biri VKN checksum'ını geçtiği için bu kural gerekli. İsterseniz kapatabilirsiniz.
- Önek ya da ayraç içermeyen 10 haneli bir sayı, yalnızca cep telefonu gibi görünüyorsa (50x, 53x, 54x, 55x, 56x) telefon sayılır.
- Yabancı IBAN ve telefonlar, diplomatik veya askerî plakalar kapsam dışıdır.
- LLM ara katmanı yalnızca metin içeriğini ve `Instructions` alanını tarar. Görseller, dosyalar ve araç çağrıları olduğu gibi geçer.
- Maskeleme riski azaltır, veriyi anonim hâle getirmez. Maskeli bir TCKN, ad ve şehirle birlikte kişiyi yine tanımlatabilir.

### Hukuki tavsiye değildir

Bu kütüphane teknik bir araçtır. Kullanmanız sizi tek başına KVKK'ya uyumlu yapmaz ve buradaki hiçbir bilgi hukuki tavsiye değildir. Hangi veriyi işleyeceğiniz, ne kadar saklayacağınız ve ne zaman sileceğiniz konusunda bir hukuk danışmanına başvurun.

## License

MIT © 2026 Anıl Düz
