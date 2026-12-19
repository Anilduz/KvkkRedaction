namespace KvkkRedaction.Validation;

/// <summary>A small, permissive e-mail syntax check used to decide what to mask. It is not an RFC 5322 validator.</summary>
public static class EmailAddress
{
    /// <summary>Returns true when the value looks like local@domain.tld.</summary>
    public static bool IsValid(ReadOnlySpan<char> value)
    {
        var at = value.IndexOf('@');
        if (at <= 0 || at != value.LastIndexOf('@') || at == value.Length - 1)
        {
            return false;
        }

        var domain = value[(at + 1)..];
        var dot = domain.LastIndexOf('.');
        if (dot <= 0 || dot >= domain.Length - 2 || domain[0] == '.')
        {
            return false;
        }

        foreach (var c in value)
        {
            if (char.IsWhiteSpace(c) || c is '<' or '>' or '(' or ')' or ',' or ';' or ':' or '"')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Returns true when the value looks like an e-mail address.</summary>
    public static bool IsValid(string? value) => value is not null && IsValid(value.AsSpan());
}
