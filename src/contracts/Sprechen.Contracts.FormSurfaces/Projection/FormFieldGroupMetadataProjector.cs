using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormSurfaces;

namespace Sprechen.Contracts.FormSurfaces;

/// <summary>
/// Löst Texte einer Feldgruppe anhand von Sprache und Anrede auf, damit ihre Darstellung die Beschriftungen des Vertrags verwendet.
/// </summary>
internal sealed class FormFieldGroupMetadataProjector
{
    public FormSurfaceFieldGroupInfo Project(
        FormContract contract,
        FieldGroupDefinition fieldGroup,
        string requestedLanguage,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(fieldGroup);
        if (fieldGroup.FieldGroupId == default)
        {
            throw new ArgumentException("FieldGroupId must be provided.", nameof(fieldGroup));
        }

        FormSurfaceLocalizedText.ValidateLanguageAndPoliteness(requestedLanguage, politenessLevel);

        var fieldGroupId = fieldGroup.FieldGroupId.Value;
        var title = FormSurfaceLocalizedText.ResolveTrimmed(contract, fieldGroup.Title, requestedLanguage, politenessLevel) ?? fieldGroupId;
        var voiceSummary = FormSurfaceLocalizedText.ResolveOptionalTrimmed(contract, fieldGroup.VoiceSummary, requestedLanguage, politenessLevel);
        var description = FormSurfaceLocalizedText.ResolveOptionalTrimmed(contract, fieldGroup.Description, requestedLanguage, politenessLevel);

        return new FormSurfaceFieldGroupInfo(fieldGroupId, title, description, voiceSummary);
    }
}
