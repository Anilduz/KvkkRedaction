using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using KvkkRedaction.Scanning;
using KvkkRedaction.Testing;

BenchmarkRunner.Run<ScannerBenchmarks>(args: args);

[MemoryDiagnoser]
public class ScannerBenchmarks
{
    private string _clean = "";
    private string _withPii = "";
    private string _longLog = "";

    [GlobalSetup]
    public void Setup()
    {
        var fake = new FakeTurkishData(1);
        _clean = "GET /api/orders/20261219-000417 200 OK in 12 ms, trace 3f2504e0-4f89-11d3-9a0c-0305e82c3301";
        _withPii = $"Customer {fake.Tckn()} paid from {fake.Iban()}, phone {fake.MobilePhone()}, mail deneme@example.com";
        _longLog = string.Join('\n', Enumerable.Range(0, 200).Select(i => i % 10 == 0 ? _withPii : _clean));
    }

    [Benchmark(Baseline = true)]
    public string MaskCleanLine() => TurkishPiiScanner.Default.Mask(_clean);

    [Benchmark]
    public string MaskLineWithPii() => TurkishPiiScanner.Default.Mask(_withPii);

    [Benchmark]
    public string Mask200LineLog() => TurkishPiiScanner.Default.Mask(_longLog);
}
