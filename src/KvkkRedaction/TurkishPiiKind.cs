namespace KvkkRedaction;

/// <summary>
/// The kinds of Turkish personal data this library knows how to validate, mask and pseudonymize.
/// </summary>
public enum TurkishPiiKind
{
    /// <summary>T.C. kimlik numarası (11-digit national identity number).</summary>
    Tckn,

    /// <summary>Vergi kimlik numarası (10-digit tax identity number).</summary>
    Vkn,

    /// <summary>Turkish IBAN (TR + 24 digits).</summary>
    Iban,

    /// <summary>Turkish mobile or landline phone number.</summary>
    Phone,

    /// <summary>E-mail address.</summary>
    Email,

    /// <summary>Vehicle license plate (plaka).</summary>
    Plate,

    /// <summary>Postal address.</summary>
    Address,

    /// <summary>Date of birth.</summary>
    DateOfBirth,

    /// <summary>Person name.</summary>
    PersonName,
}
