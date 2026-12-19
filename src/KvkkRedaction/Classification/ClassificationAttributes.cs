using Microsoft.Extensions.Compliance.Classification;

namespace KvkkRedaction;

/// <summary>Marks a member that holds a T.C. kimlik numarası (TCKN).</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class TcknAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="TcknAttribute"/> class.</summary>
    public TcknAttribute()
        : base(TurkishDataTaxonomy.Tckn)
    {
    }
}

/// <summary>Marks a member that holds a vergi kimlik numarası (VKN).</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class VknAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="VknAttribute"/> class.</summary>
    public VknAttribute()
        : base(TurkishDataTaxonomy.Vkn)
    {
    }
}

/// <summary>Marks a member that holds a Turkish IBAN.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class TrIbanAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="TrIbanAttribute"/> class.</summary>
    public TrIbanAttribute()
        : base(TurkishDataTaxonomy.Iban)
    {
    }
}

/// <summary>Marks a member that holds a Turkish phone number.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class TrPhoneAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="TrPhoneAttribute"/> class.</summary>
    public TrPhoneAttribute()
        : base(TurkishDataTaxonomy.Phone)
    {
    }
}

/// <summary>Marks a member that holds an e-mail address.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class EmailPiiAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="EmailPiiAttribute"/> class.</summary>
    public EmailPiiAttribute()
        : base(TurkishDataTaxonomy.Email)
    {
    }
}

/// <summary>Marks a member that holds a vehicle license plate.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class TrPlateAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="TrPlateAttribute"/> class.</summary>
    public TrPlateAttribute()
        : base(TurkishDataTaxonomy.Plate)
    {
    }
}

/// <summary>Marks a member that holds a postal address.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class PostalAddressAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="PostalAddressAttribute"/> class.</summary>
    public PostalAddressAttribute()
        : base(TurkishDataTaxonomy.Address)
    {
    }
}

/// <summary>Marks a member that holds a date of birth.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class DateOfBirthAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="DateOfBirthAttribute"/> class.</summary>
    public DateOfBirthAttribute()
        : base(TurkishDataTaxonomy.DateOfBirth)
    {
    }
}

/// <summary>Marks a member that holds a person name.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class PersonNameAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="PersonNameAttribute"/> class.</summary>
    public PersonNameAttribute()
        : base(TurkishDataTaxonomy.PersonName)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: health data.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class HealthDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="HealthDataAttribute"/> class.</summary>
    public HealthDataAttribute()
        : base(TurkishDataTaxonomy.Health)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: religion, sect or other beliefs.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class ReligionDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="ReligionDataAttribute"/> class.</summary>
    public ReligionDataAttribute()
        : base(TurkishDataTaxonomy.Religion)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: biometric data.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class BiometricDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="BiometricDataAttribute"/> class.</summary>
    public BiometricDataAttribute()
        : base(TurkishDataTaxonomy.Biometric)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: genetic data.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class GeneticDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="GeneticDataAttribute"/> class.</summary>
    public GeneticDataAttribute()
        : base(TurkishDataTaxonomy.Genetic)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: race or ethnic origin.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class EthnicityDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="EthnicityDataAttribute"/> class.</summary>
    public EthnicityDataAttribute()
        : base(TurkishDataTaxonomy.RaceOrEthnicity)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: political opinion.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class PoliticalOpinionDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="PoliticalOpinionDataAttribute"/> class.</summary>
    public PoliticalOpinionDataAttribute()
        : base(TurkishDataTaxonomy.PoliticalOpinion)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: philosophical belief.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class PhilosophicalBeliefDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="PhilosophicalBeliefDataAttribute"/> class.</summary>
    public PhilosophicalBeliefDataAttribute()
        : base(TurkishDataTaxonomy.PhilosophicalBelief)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: appearance and dress.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class AppearanceDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="AppearanceDataAttribute"/> class.</summary>
    public AppearanceDataAttribute()
        : base(TurkishDataTaxonomy.Appearance)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: association, foundation or union membership.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class MembershipDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="MembershipDataAttribute"/> class.</summary>
    public MembershipDataAttribute()
        : base(TurkishDataTaxonomy.Membership)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: sexual life.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class SexualLifeDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="SexualLifeDataAttribute"/> class.</summary>
    public SexualLifeDataAttribute()
        : base(TurkishDataTaxonomy.SexualLife)
    {
    }
}

/// <summary>Marks a member that holds KVKK special category: criminal conviction and security measures.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = false)]
public sealed class CriminalRecordDataAttribute : DataClassificationAttribute
{
    /// <summary>Initializes a new instance of the <see cref="CriminalRecordDataAttribute"/> class.</summary>
    public CriminalRecordDataAttribute()
        : base(TurkishDataTaxonomy.CriminalRecord)
    {
    }
}
