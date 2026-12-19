using KvkkRedaction.Redaction;
using Microsoft.Extensions.Compliance.Classification;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Compliance.Redaction;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers the KVKK redactors on an <see cref="IRedactionBuilder"/>.</summary>
public static class KvkkRedactionBuilderExtensions
{
    /// <summary>
    /// Maps every <see cref="KvkkRedaction.TurkishDataTaxonomy"/> classification to its redactor.
    /// Special categories are always erased.
    /// </summary>
    public static IRedactionBuilder AddKvkkRedaction(this IRedactionBuilder builder, Action<KvkkRedactionOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var options = builder.Services.AddOptions<KvkkRedactionOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        return Register(builder, options);
    }

    /// <summary>Same as <see cref="AddKvkkRedaction(IRedactionBuilder, Action{KvkkRedactionOptions}?)"/>, bound to a configuration section.</summary>
    public static IRedactionBuilder AddKvkkRedaction(this IRedactionBuilder builder, IConfigurationSection section)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(section);
        var options = builder.Services.AddOptions<KvkkRedactionOptions>().Bind(section);
        return Register(builder, options);
    }

    private static IRedactionBuilder Register(IRedactionBuilder builder, OptionsBuilder<KvkkRedactionOptions> options)
    {
        options.Validate(o => o.Validate() is null, "Invalid KvkkRedaction options: check HmacKey and PseudonymLength.");

        builder.SetRedactor<TcknRedactor>(KvkkRedaction.TurkishDataTaxonomy.Tckn);
        builder.SetRedactor<VknRedactor>(KvkkRedaction.TurkishDataTaxonomy.Vkn);
        builder.SetRedactor<TrIbanRedactor>(KvkkRedaction.TurkishDataTaxonomy.Iban);
        builder.SetRedactor<TrPhoneRedactor>(KvkkRedaction.TurkishDataTaxonomy.Phone);
        builder.SetRedactor<EmailRedactor>(KvkkRedaction.TurkishDataTaxonomy.Email);
        builder.SetRedactor<TrPlateRedactor>(KvkkRedaction.TurkishDataTaxonomy.Plate);
        builder.SetRedactor<AddressRedactor>(KvkkRedaction.TurkishDataTaxonomy.Address);
        builder.SetRedactor<DateOfBirthRedactor>(KvkkRedaction.TurkishDataTaxonomy.DateOfBirth);
        builder.SetRedactor<PersonNameRedactor>(KvkkRedaction.TurkishDataTaxonomy.PersonName);
        builder.SetRedactor<SpecialCategoryRedactor>(
            KvkkRedaction.TurkishDataTaxonomy.SpecialCategories.Select(c => new DataClassificationSet(c)).ToArray());

        return builder;
    }
}
