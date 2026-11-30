using System.Globalization;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Setzt nummerierte Bestandsansagen zusammen und wählt bei Mehrdeutigkeit die Ansage
/// anhand der Kandidatenzahl. Die Modellschlüssel stammen aus der jeweiligen Auswahlebene.
/// </summary>
internal sealed class SelectionInventoryPromptComposer(
    string itemPromptId,
    string trailingPromptId,
    string shortAmbiguityPromptId,
    string refineOrListPromptId)
{
    internal SelectionDialogPrompt BuildAmbiguityPrompt<TSelection>(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<TSelection>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        where TSelection : class
    {
        ArgumentNullException.ThrowIfNull(promptContext);
        ArgumentNullException.ThrowIfNull(candidates);
        if (candidates.Count < SelectionCandidateAnnouncementThresholds.MinAmbiguityCandidateCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(candidates),
                candidates.Count,
                "An ambiguity prompt requires at least two candidates.");
        }

        if (candidates.Count > SelectionCandidateAnnouncementThresholds.MaxDirectlyAnnouncedCandidates)
        {
            return BuildCountPrompt(promptContext, refineOrListPromptId, isoCode, politenessLevel, candidates.Count);
        }

        return BuildInventoryPrompt(promptContext, candidates, shortAmbiguityPromptId, isoCode, politenessLevel);
    }

    internal SelectionDialogPrompt BuildInventoryPrompt<TSelection>(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<TSelection>> candidates,
        string introPromptId,
        string isoCode,
        PolitenessLevel politenessLevel)
        where TSelection : class
    {
        ArgumentNullException.ThrowIfNull(promptContext);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentException.ThrowIfNullOrWhiteSpace(introPromptId);
        ArgumentException.ThrowIfNullOrWhiteSpace(isoCode);

        if (candidates.Count == 0)
        {
            return SelectionDialogPrompt.FromText(string.Empty);
        }

        return CatalogPromptComposer.BuildNumberedSequenceSelectionPrompt(
            new CatalogNumberedSequencePromptRequest<SelectionCandidate<TSelection>>(
                promptContext,
                candidates,
                isoCode,
                politenessLevel,
                new CatalogPromptSegment(introPromptId, CreateCountParameters(candidates.Count)),
                new CatalogPromptItemSegment<SelectionCandidate<TSelection>>(
                    itemPromptId,
                    static (_, candidate) => new Dictionary<string, string?>
                    {
                        [CatalogPromptTemplateParameterNames.Number] = candidate.StableNumber.ToString(CultureInfo.InvariantCulture),
                        [CatalogPromptTemplateParameterNames.Name] = candidate.DisplayName
                    }),
                new CatalogPromptSegment(trailingPromptId)));
    }

    internal static SelectionDialogPrompt BuildCountPrompt(
        CatalogPromptContext promptContext,
        string promptId,
        string isoCode,
        PolitenessLevel politenessLevel,
        int count)
        => SelectionDialogPrompt.FromText(
            CatalogPromptComposer.ResolvePromptOrThrow(
                promptContext,
                promptId,
                isoCode,
                politenessLevel,
                CreateCountParameters(count)));

    private static IReadOnlyDictionary<string, string?> CreateCountParameters(int count)
        => new Dictionary<string, string?>
        {
            [CatalogPromptTemplateParameterNames.Count] = count.ToString(CultureInfo.InvariantCulture)
        };
}
