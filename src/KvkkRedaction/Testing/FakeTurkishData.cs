using System.Globalization;
using System.Text;
using KvkkRedaction.Validation;

namespace KvkkRedaction.Testing;

/// <summary>
/// Generates checksum-valid but random identifiers for tests and demos, so no real person's numbers end up in
/// source code. Use a fixed seed for repeatable tests. Do not use generated values outside tests and demos.
/// </summary>
public sealed class FakeTurkishData
{
    private readonly Random _random;

    /// <summary>Creates a generator. Pass a seed for repeatable output.</summary>
    public FakeTurkishData(int? seed = null) => _random = seed is null ? new Random() : new Random(seed.Value);

    /// <summary>A random TCKN with valid check digits.</summary>
    public string Tckn()
    {
        Span<char> d = stackalloc char[11];
        d[0] = (char)('1' + _random.Next(9));
        for (var i = 1; i < 9; i++)
        {
            d[i] = (char)('0' + _random.Next(10));
        }

        var (tenth, eleventh) = Validation.Tckn.ComputeCheckDigits(d[..9]);
        d[9] = (char)('0' + tenth);
        d[10] = (char)('0' + eleventh);
        return new string(d);
    }

    /// <summary>A random VKN with a valid check digit.</summary>
    public string Vkn()
    {
        Span<char> d = stackalloc char[10];
        for (var i = 0; i < 9; i++)
        {
            d[i] = (char)('0' + _random.Next(10));
        }

        d[9] = (char)('0' + Validation.Vkn.ComputeCheckDigit(d[..9]));
        return new string(d);
    }

    /// <summary>A random Turkish IBAN (compact form) with valid check digits. Bank code starts with 9 and does not belong to a real bank.</summary>
    public string Iban()
    {
        var bban = new StringBuilder(22);
        bban.Append('9');
        for (var i = 1; i < 5; i++)
        {
            bban.Append((char)('0' + _random.Next(10)));
        }

        bban.Append('0');
        for (var i = 0; i < 16; i++)
        {
            bban.Append((char)('0' + _random.Next(10)));
        }

        var b = bban.ToString();
        return "TR" + TrIban.ComputeCheckDigits(b) + b;
    }

    /// <summary>A random mobile number in the 5XX range, formatted as 05XX XXX XX XX.</summary>
    public string MobilePhone()
    {
        var operators = new[] { "50", "53", "54", "55" };
        var n = operators[_random.Next(operators.Length)] + _random.Next(10) + _random.Next(0, 10_000_000).ToString("0000000", CultureInfo.InvariantCulture);
        return $"0{n[..3]} {n.Substring(3, 3)} {n.Substring(6, 2)} {n.Substring(8, 2)}";
    }

    /// <summary>A random plate such as 34 ABC 123 (letters avoid Q, W, X).</summary>
    public string Plate()
    {
        const string letters = "ABCDEFGHIJKLMNOPRSTUVYZ";
        var province = (_random.Next(81) + 1).ToString("00", CultureInfo.InvariantCulture);
        var count = _random.Next(1, 4);
        var l = new string(Enumerable.Range(0, count).Select(_ => letters[_random.Next(letters.Length)]).ToArray());
        var digits = count switch { 1 => 4, 2 => 3 + _random.Next(2), _ => 2 + _random.Next(2) };
        var number = _random.Next(1, (int)Math.Pow(10, digits)).ToString(new string('0', digits), CultureInfo.InvariantCulture);
        return $"{province} {l} {number}";
    }

    /// <summary>An e-mail address on the reserved example.com domain.</summary>
    public string Email(string localPart = "test.user") => $"{localPart}@example.com";
}
