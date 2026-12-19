using Microsoft.Extensions.Compliance.Classification;

namespace KvkkRedaction;

/// <summary>
/// Data classifications for Turkish personal data, for use with Microsoft.Extensions.Compliance.
/// </summary>
/// <remarks>
/// Regular identifiers live in the <see cref="TaxonomyName"/> taxonomy. The special categories of
/// personal data listed in KVKK article 6 live in <see cref="SpecialCategoryTaxonomyName"/> and are always
/// erased by the redactors registered with <c>AddKvkkRedaction</c>.
/// </remarks>
public static class TurkishDataTaxonomy
{
    /// <summary>Taxonomy name for regular Turkish personal data.</summary>
    public const string TaxonomyName = "TurkishPii";

    /// <summary>Taxonomy name for KVKK special categories of personal data (özel nitelikli kişisel veri).</summary>
    public const string SpecialCategoryTaxonomyName = "KvkkSpecialCategory";

    /// <summary>T.C. kimlik numarası.</summary>
    public static DataClassification Tckn { get; } = new(TaxonomyName, nameof(Tckn));

    /// <summary>Vergi kimlik numarası.</summary>
    public static DataClassification Vkn { get; } = new(TaxonomyName, nameof(Vkn));

    /// <summary>Turkish IBAN.</summary>
    public static DataClassification Iban { get; } = new(TaxonomyName, nameof(Iban));

    /// <summary>Turkish phone number.</summary>
    public static DataClassification Phone { get; } = new(TaxonomyName, nameof(Phone));

    /// <summary>E-mail address.</summary>
    public static DataClassification Email { get; } = new(TaxonomyName, nameof(Email));

    /// <summary>Vehicle license plate.</summary>
    public static DataClassification Plate { get; } = new(TaxonomyName, nameof(Plate));

    /// <summary>Postal address.</summary>
    public static DataClassification Address { get; } = new(TaxonomyName, nameof(Address));

    /// <summary>Date of birth.</summary>
    public static DataClassification DateOfBirth { get; } = new(TaxonomyName, nameof(DateOfBirth));

    /// <summary>Person name.</summary>
    public static DataClassification PersonName { get; } = new(TaxonomyName, nameof(PersonName));

    /// <summary>Health data (sağlık verisi).</summary>
    public static DataClassification Health { get; } = new(SpecialCategoryTaxonomyName, nameof(Health));

    /// <summary>Religion, sect or other beliefs (din, mezhep veya diğer inançlar).</summary>
    public static DataClassification Religion { get; } = new(SpecialCategoryTaxonomyName, nameof(Religion));

    /// <summary>Biometric data (biyometrik veri).</summary>
    public static DataClassification Biometric { get; } = new(SpecialCategoryTaxonomyName, nameof(Biometric));

    /// <summary>Genetic data (genetik veri).</summary>
    public static DataClassification Genetic { get; } = new(SpecialCategoryTaxonomyName, nameof(Genetic));

    /// <summary>Race or ethnic origin (ırk, etnik köken).</summary>
    public static DataClassification RaceOrEthnicity { get; } = new(SpecialCategoryTaxonomyName, nameof(RaceOrEthnicity));

    /// <summary>Political opinion (siyasi düşünce).</summary>
    public static DataClassification PoliticalOpinion { get; } = new(SpecialCategoryTaxonomyName, nameof(PoliticalOpinion));

    /// <summary>Philosophical belief (felsefi inanç).</summary>
    public static DataClassification PhilosophicalBelief { get; } = new(SpecialCategoryTaxonomyName, nameof(PhilosophicalBelief));

    /// <summary>Appearance and dress (kılık ve kıyafet).</summary>
    public static DataClassification Appearance { get; } = new(SpecialCategoryTaxonomyName, nameof(Appearance));

    /// <summary>Association, foundation or union membership (dernek, vakıf ya da sendika üyeliği).</summary>
    public static DataClassification Membership { get; } = new(SpecialCategoryTaxonomyName, nameof(Membership));

    /// <summary>Sexual life (cinsel hayat).</summary>
    public static DataClassification SexualLife { get; } = new(SpecialCategoryTaxonomyName, nameof(SexualLife));

    /// <summary>Criminal convictions and security measures (ceza mahkûmiyeti ve güvenlik tedbirleri).</summary>
    public static DataClassification CriminalRecord { get; } = new(SpecialCategoryTaxonomyName, nameof(CriminalRecord));

    /// <summary>All KVKK special category classifications.</summary>
    public static IReadOnlyList<DataClassification> SpecialCategories { get; } =
    [
        Health, Religion, Biometric, Genetic, RaceOrEthnicity, PoliticalOpinion,
        PhilosophicalBelief, Appearance, Membership, SexualLife, CriminalRecord,
    ];

    /// <summary>Returns the classification for a <see cref="TurkishPiiKind"/>.</summary>
    public static DataClassification For(TurkishPiiKind kind) => kind switch
    {
        TurkishPiiKind.Tckn => Tckn,
        TurkishPiiKind.Vkn => Vkn,
        TurkishPiiKind.Iban => Iban,
        TurkishPiiKind.Phone => Phone,
        TurkishPiiKind.Email => Email,
        TurkishPiiKind.Plate => Plate,
        TurkishPiiKind.Address => Address,
        TurkishPiiKind.DateOfBirth => DateOfBirth,
        TurkishPiiKind.PersonName => PersonName,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>Returns true when the classification is one of the KVKK special categories.</summary>
    public static bool IsSpecialCategory(DataClassification classification) =>
        classification.TaxonomyName == SpecialCategoryTaxonomyName;
}
