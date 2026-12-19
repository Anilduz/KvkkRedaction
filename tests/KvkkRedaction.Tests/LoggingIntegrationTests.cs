using KvkkRedaction.Redaction;
using KvkkRedaction.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace KvkkRedaction.Tests;

public sealed class CustomerDto
{
    public int Id { get; set; }

    [PersonName]
    public string FullName { get; set; } = "";

    [Tckn]
    public string NationalId { get; set; } = "";

    [TrIban]
    public string Iban { get; set; } = "";

    [TrPhone]
    public string Phone { get; set; } = "";

    [EmailPii]
    public string Email { get; set; } = "";

    [TrPlate]
    public string Plate { get; set; } = "";

    [PostalAddress]
    public string Address { get; set; } = "";

    [HealthData]
    public string? HealthNote { get; set; }

    public string City { get; set; } = "";
}

internal static partial class TestLog
{
    [LoggerMessage(LogLevel.Information, "Customer registered")]
    public static partial void CustomerRegistered(ILogger logger, [LogProperties] CustomerDto customer);

    [LoggerMessage(LogLevel.Information, "Payment sent to {Iban} by {NationalId}")]
    public static partial void PaymentSent(ILogger logger, [TrIban] string iban, [Tckn] string nationalId);
}

public class LoggingIntegrationTests
{
    private readonly FakeTurkishData _fake = new(31);

    private static (ILogger Logger, FakeLogCollector Collector) CreateLogger(Action<KvkkRedactionOptions>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.EnableRedaction().AddFakeLogging());
        services.AddRedaction(r => r.AddKvkkRedaction(configure));
        var sp = services.BuildServiceProvider();
        return (sp.GetRequiredService<ILoggerFactory>().CreateLogger("test"), sp.GetFakeLogCollector());
    }

    private CustomerDto NewCustomer() => new()
    {
        Id = 7,
        FullName = "Deneme Kişi",
        NationalId = _fake.Tckn(),
        Iban = _fake.Iban(),
        Phone = "0532 000 00 34",
        Email = "deneme.kisi@example.com",
        Plate = "34 ABC 123",
        Address = "Örnek Mah. Deneme Sok. No:1",
        HealthNote = "placeholder",
        City = "İstanbul",
    };

    private static string? Get(FakeLogRecord record, string key) =>
        record.StructuredState!.FirstOrDefault(p => p.Key == key).Value;

    [Fact]
    public void Classified_properties_are_masked_in_structured_logs()
    {
        var (logger, collector) = CreateLogger();
        var customer = NewCustomer();

        TestLog.CustomerRegistered(logger, customer);

        var record = collector.LatestRecord;
        Assert.Equal($"{customer.NationalId[..3]}******{customer.NationalId[9..]}", Get(record, "customer.NationalId"));
        Assert.Equal("+90 5** *** ** 34", Get(record, "customer.Phone"));
        Assert.Equal("d***@example.com", Get(record, "customer.Email"));
        Assert.Equal("34 *** ***", Get(record, "customer.Plate"));
        Assert.Equal("D***** K***", Get(record, "customer.FullName"));
        Assert.Equal("***", Get(record, "customer.Address"));
        Assert.StartsWith("TR", Get(record, "customer.Iban"));
        Assert.Contains("**** ****", Get(record, "customer.Iban"));
    }

    [Fact]
    public void Special_category_and_unclassified_properties()
    {
        var (logger, collector) = CreateLogger();
        TestLog.CustomerRegistered(logger, NewCustomer());

        var record = collector.LatestRecord;
        Assert.Equal(string.Empty, Get(record, "customer.HealthNote"));
        Assert.Equal("İstanbul", Get(record, "customer.City"));
        Assert.Equal("7", Get(record, "customer.Id"));
    }

    [Fact]
    public void No_raw_value_appears_anywhere_in_the_record()
    {
        var (logger, collector) = CreateLogger();
        var customer = NewCustomer();
        TestLog.CustomerRegistered(logger, customer);

        var all = string.Join("|", collector.LatestRecord.StructuredState!.Select(p => p.Value)) + collector.LatestRecord.Message;
        Assert.DoesNotContain(customer.NationalId, all);
        Assert.DoesNotContain(customer.Iban, all);
        Assert.DoesNotContain("deneme.kisi", all);
        Assert.DoesNotContain("placeholder", all);
    }

    [Fact]
    public void Classified_parameters_are_redacted_in_the_message_template()
    {
        var (logger, collector) = CreateLogger();
        var tckn = _fake.Tckn();
        TestLog.PaymentSent(logger, _fake.Iban(), tckn);

        var record = collector.LatestRecord;
        Assert.DoesNotContain(tckn, record.Message);
        Assert.Contains($"{tckn[..3]}******{tckn[9..]}", record.Message);
    }

    [Fact]
    public void Pseudonymize_mode_flows_through_logging()
    {
        var (logger, collector) = CreateLogger(o =>
        {
            o.Modes[TurkishPiiKind.Tckn] = RedactionMode.Pseudonymize;
            o.HmacKey = RedactorTests.TestKey;
        });

        var customer = NewCustomer();
        TestLog.CustomerRegistered(logger, customer);
        TestLog.CustomerRegistered(logger, customer);

        var snapshot = collector.GetSnapshot();
        var first = Get(snapshot[0], "customer.NationalId");
        Assert.Matches("^tckn:[0-9a-f]{16}$", first);
        Assert.Equal(first, Get(snapshot[1], "customer.NationalId"));
    }
}
