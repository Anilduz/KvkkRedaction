using KvkkRedaction;
using KvkkRedaction.Scanning;
using KvkkRedaction.Testing;

var builder = WebApplication.CreateBuilder(args);

// 1. Turn on redaction for ILogger and print structured state as JSON so you can see the result.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(o => o.JsonWriterOptions = new() { Indented = true });
builder.Logging.EnableRedaction();

// 2. Map the Turkish data classifications to the KVKK redactors. Settings come from appsettings.json.
builder.Services.AddRedaction(r => r.AddKvkkRedaction(builder.Configuration.GetSection("KvkkRedaction")));

var app = builder.Build();

app.MapPost("/customers", (CustomerDto customer, ILogger<Program> logger) =>
{
    Log.CustomerCreated(logger, customer);
    return Results.Created($"/customers/{customer.Id}", new { customer.Id });
});

// Generates a customer with checksum-valid but random (fake) numbers and logs it.
app.MapGet("/demo", (ILogger<Program> logger) =>
{
    var fake = new FakeTurkishData();
    var customer = new CustomerDto
    {
        Id = Random.Shared.Next(1, 1000),
        FullName = "Deneme Kullanıcı",
        NationalId = fake.Tckn(),
        TaxId = fake.Vkn(),
        Iban = fake.Iban(),
        Phone = fake.MobilePhone(),
        Email = fake.Email("deneme.kullanici"),
        Plate = fake.Plate(),
        Address = "Örnek Mah. Deneme Sok. No:1 Kadıköy/İstanbul",
        City = "İstanbul",
    };

    Log.CustomerCreated(logger, customer);

    // Free text (e.g. an exception message) is not covered by data classification. Use the scanner for that.
    var error = $"Duplicate key: Customers.NationalId = '{customer.NationalId}'";
    Log.Failure(logger, TurkishPiiScanner.Default.Mask(error));

    return Results.Ok(new { message = "Logged. Check the console output.", customer.Id });
});

app.Run();

public sealed class CustomerDto
{
    public int Id { get; set; }

    [PersonName]
    public string FullName { get; set; } = "";

    [Tckn]
    public string NationalId { get; set; } = "";

    [Vkn]
    public string? TaxId { get; set; }

    [TrIban]
    public string? Iban { get; set; }

    [TrPhone]
    public string Phone { get; set; } = "";

    [EmailPii]
    public string Email { get; set; } = "";

    [TrPlate]
    public string? Plate { get; set; }

    [PostalAddress]
    public string? Address { get; set; }

    public string? City { get; set; }
}

internal static partial class Log
{
    [LoggerMessage(LogLevel.Information, "Customer created")]
    public static partial void CustomerCreated(ILogger logger, [LogProperties] CustomerDto customer);

    [LoggerMessage(LogLevel.Warning, "Operation failed: {Error}")]
    public static partial void Failure(ILogger logger, string error);
}
