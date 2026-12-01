using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.Contracts.FormSurfaces;

/// <summary>
/// Löst Feldtexte anhand von Sprache und Anrede auf. Bei fehlender Beschriftung
/// dient die Feldkennung als Ersatz, damit das Feld benannt bleibt.
/// </summary>
internal sealed class FormAccessibilityLabelSelector
{
    public string SelectLabel(
        FormContract contract,
        FieldDefinition field,
        string requestedLanguage,
        PolitenessLevel politenessLevel)
    {
        ValidateInputs(contract, field, requestedLanguage, politenessLevel);

        var fieldId = field.FieldId.Value;
        return FormSurfaceLocalizedText.ResolveTrimmed(contract, field.Label, requestedLanguage, politenessLevel) ?? fieldId;
    }

    public string? SelectHelpText(
        FormContract contract,
        FieldDefinition field,
        string requestedLanguage,
        PolitenessLevel politenessLevel)
    {
        ValidateInputs(contract, field, requestedLanguage, politenessLevel);

        return FormSurfaceLocalizedText.ResolveOptionalTrimmed(contract, field.HelpText, requestedLanguage, politenessLevel);
    }

    public string? SelectPlaceholder(
        FormContract contract,
        FieldDefinition field,
        string requestedLanguage,
        PolitenessLevel politenessLevel)
    {
        ValidateInputs(contract, field, requestedLanguage, politenessLevel);

        return FormSurfaceLocalizedText.ResolveOptionalTrimmed(contract, field.Placeholder, requestedLanguage, politenessLevel);
    }

    public IReadOnlyList<string>? SelectExamples(
        FormContract contract,
        FieldDefinition field,
        string requestedLanguage,
        PolitenessLevel politenessLevel)
    {
        ValidateInputs(contract, field, requestedLanguage, politenessLevel);

        if (field.Examples is not { Count: > 0 })
        {
            return null;
        }

        var examples = new List<string>(field.Examples.Count);
        foreach (var example in field.Examples)
        {
            if (FormSurfaceLocalizedText.ResolveOptionalTrimmed(contract, example, requestedLanguage, politenessLevel) is { } resolvedExample)
            {
                examples.Add(resolvedExample);
            }
        }

        return examples.Count > 0 ? examples : null;
    }

    public string? SelectAccessibleDescription(
        FormContract contract,
        FieldDefinition field,
        string requestedLanguage,
        PolitenessLevel politenessLevel)
    {
        ValidateInputs(contract, field, requestedLanguage, politenessLevel);

        return FormSurfaceLocalizedText.ResolveOptionalTrimmed(
            contract,
            field.Projections?.Html?.AccessibleDescription,
            requestedLanguage,
            politenessLevel);
    }

    private static void ValidateInputs(
        FormContract contract,
        FieldDefinition field,
        string requestedLanguage,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(field);
        if (field.FieldId == default)
        {
            throw new ArgumentException("FieldId must be provided.", nameof(field));
        }

        FormSurfaceLocalizedText.ValidateLanguageAndPoliteness(requestedLanguage, politenessLevel);
    }
}
