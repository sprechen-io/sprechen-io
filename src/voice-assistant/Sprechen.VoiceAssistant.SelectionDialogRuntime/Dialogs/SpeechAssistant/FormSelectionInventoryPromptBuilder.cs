using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Baut Ansagen für die verfügbaren Formulare und für mehrdeutige Auswahlergebnisse.
/// Direkt genannte Kandidaten behalten ihre stabilen Nummern. Bei größeren Beständen
/// wird zunächst eine Eingrenzung oder die vollständige Auflistung angeboten.
/// </summary>
internal sealed class FormSelectionInventoryPromptBuilder
{
    private static readonly SelectionInventoryPromptComposer Inventory = new(
        itemPromptId: CatalogDialogPromptIds.FormListItem,
        trailingPromptId: CatalogDialogPromptIds.FormListSelectPrompt,
        shortAmbiguityPromptId: CatalogDialogPromptIds.FormAmbiguityShortIntro,
        refineOrListPromptId: CatalogDialogPromptIds.FormAmbiguityRefineOrList);

    internal SelectionDialogPrompt GetAnnouncingPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<FormInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(promptContext);
        ArgumentNullException.ThrowIfNull(candidates);

        if (candidates.Count == 0)
        {
            return SelectionDialogPrompt.FromText(string.Empty);
        }

        if (candidates.Count > SelectionCandidateAnnouncementThresholds.MaxDirectlyAnnouncedCandidates)
        {
            return GetAmbiguityPrompt(promptContext, candidates, isoCode, politenessLevel);
        }

        if (candidates.Count > SelectionCandidateAnnouncementThresholds.SingleCandidateCount)
        {
            return Inventory.BuildInventoryPrompt(
                promptContext,
                candidates,
                CatalogDialogPromptIds.FormAnnouncing,
                isoCode,
                politenessLevel);
        }

        return SelectionInventoryPromptComposer.BuildCountPrompt(
            promptContext,
            CatalogDialogPromptIds.FormAnnouncing,
            isoCode,
            politenessLevel,
            candidates.Count);
    }

    internal SelectionDialogPrompt GetSingleFormPrompt(
        CatalogPromptContext promptContext,
        FormInfo form,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(form);
        return SelectionDialogPrompt.FromText(
            CatalogPromptComposer.ResolvePromptOrThrow(
                promptContext,
                CatalogDialogPromptIds.FormSingle,
                isoCode,
                politenessLevel,
                new Dictionary<string, string?>
                {
                    [CatalogPromptTemplateParameterNames.Name] = form.DisplayName
                }));
    }

    internal SelectionDialogPrompt GetListPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<FormInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        => Inventory.BuildInventoryPrompt(
            promptContext,
            candidates,
            CatalogDialogPromptIds.FormListIntro,
            isoCode,
            politenessLevel);

    internal SelectionDialogPrompt GetAmbiguityPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<FormInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        => Inventory.BuildAmbiguityPrompt(promptContext, candidates, isoCode, politenessLevel);

    internal SelectionDialogPrompt GetPrerequisitesNotMetPrompt(
        CatalogPromptContext promptContext,
        FormInfo form,
        IReadOnlyList<string> missingPrerequisites,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(promptContext);
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(missingPrerequisites);

        var missingText = string.Join(", ", missingPrerequisites.Where(value => !string.IsNullOrWhiteSpace(value)));
        return SelectionDialogPrompt.FromText(
            CatalogPromptComposer.ResolvePromptOrThrow(
                promptContext,
                CatalogDialogPromptIds.FormPrerequisitesNotMet,
                isoCode,
                politenessLevel,
                new Dictionary<string, string?>
                {
                    [CatalogPromptTemplateParameterNames.Name] = form.DisplayName,
                    [CatalogPromptTemplateParameterNames.MissingPrerequisites] = missingText
                }));
    }
}
