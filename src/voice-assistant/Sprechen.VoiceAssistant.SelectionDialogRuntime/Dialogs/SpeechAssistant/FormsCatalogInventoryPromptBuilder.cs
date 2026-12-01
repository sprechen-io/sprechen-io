using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Baut Ansagen für verfügbare Anwendungen und mehrdeutige Auswahlergebnisse mit stabilen
/// Kandidatennummern. Größere Auswahlen fordern zunächst zur Eingrenzung oder Auflistung auf.
/// </summary>
internal sealed class FormsCatalogInventoryPromptBuilder
{
    private static readonly SelectionInventoryPromptComposer Inventory = new(
        itemPromptId: CatalogDialogPromptIds.AppListItem,
        trailingPromptId: CatalogDialogPromptIds.AppListSelectPrompt,
        shortAmbiguityPromptId: CatalogDialogPromptIds.AppAmbiguityShortIntro,
        refineOrListPromptId: CatalogDialogPromptIds.AppAmbiguityRefineOrList);

    internal SelectionDialogPrompt GetAnnouncingPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<ApplicationInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(promptContext);
        if (candidates is null || candidates.Count == 0)
        {
            return SelectionDialogPrompt.FromText(string.Empty);
        }

        if (candidates.Count == SelectionCandidateAnnouncementThresholds.SingleCandidateCount)
        {
            return SelectionDialogPrompt.FromText(
                CatalogPromptComposer.ResolvePromptOrThrow(
                    promptContext,
                    CatalogDialogPromptIds.AppAnnouncingSingle,
                    isoCode,
                    politenessLevel,
                    new Dictionary<string, string?>
                    {
                        [CatalogPromptTemplateParameterNames.Name] = candidates[0].DisplayName
                    }));
        }

        return candidates.Count > SelectionCandidateAnnouncementThresholds.MaxDirectlyAnnouncedCandidates
            ? GetAmbiguityPrompt(promptContext, candidates, isoCode, politenessLevel)
            : Inventory.BuildInventoryPrompt(
                promptContext,
                candidates,
                CatalogDialogPromptIds.AppAnnouncingMultiple,
                isoCode,
                politenessLevel);
    }

    internal SelectionDialogPrompt GetListPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<ApplicationInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(promptContext);
        if (candidates is null || candidates.Count == 0)
        {
            return SelectionDialogPrompt.FromText(string.Empty);
        }

        return Inventory.BuildInventoryPrompt(
            promptContext,
            candidates,
            CatalogDialogPromptIds.AppListIntro,
            isoCode,
            politenessLevel);
    }

    internal SelectionDialogPrompt GetAmbiguityPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<ApplicationInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        => Inventory.BuildAmbiguityPrompt(promptContext, candidates, isoCode, politenessLevel);
}
