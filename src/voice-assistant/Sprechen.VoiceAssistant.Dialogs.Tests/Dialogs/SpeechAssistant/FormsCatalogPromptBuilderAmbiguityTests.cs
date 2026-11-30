using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogPromptBuilderCandidates;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogPromptBuilderTestCollection.Name)]
public sealed class FormsCatalogPromptBuilderAmbiguityTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void GetAmbiguityPrompt_WithShortCandidateSet_EnumeratesEveryCandidateWithoutConfirmationCue(
        int candidateCount)
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppAmbiguityShortIntro, ("en", "matches {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("en", "select")),
            CreatePrompt(CatalogDialogPromptIds.AppConfirmation, ("en", "CONFIRM-FIRST {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppLaunch, ("en", "LAUNCH-FIRST {{name}}")));
        var candidates = CreateCandidates(candidateCount);

        var result = FormsCatalogPromptBuilder.GetAmbiguityPrompt(
            promptContext,
            candidates,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal($"matches {candidateCount}", result.IntroText);
        Assert.Equal(candidateCount, result.ItemTexts.Length);
        Assert.Equal("select", result.TrailingText);
        foreach (var candidate in candidates)
        {
            Assert.Contains(candidate.DisplayName, result.Text, StringComparison.Ordinal);
            Assert.Contains($"item {candidate.StableNumber}", result.Text, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("CONFIRM-FIRST", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("LAUNCH-FIRST", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void GetAmbiguityPrompt_WithSixCandidates_OnlyOffersModeledRefinementPath()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppAmbiguityRefineOrList, ("en", "refine {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("en", "select")),
            CreatePrompt(CatalogDialogPromptIds.AppConfirmation, ("en", "CONFIRM-FIRST {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppLaunch, ("en", "LAUNCH-FIRST {{name}}")));
        var candidates = CreateCandidates(6);

        var result = FormsCatalogPromptBuilder.GetAmbiguityPrompt(
            promptContext,
            candidates,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("refine 6", result.Text);
        Assert.Equal("refine 6", result.IntroText);
        Assert.Empty(result.ItemTexts);
        Assert.Null(result.TrailingText);
        Assert.DoesNotContain(candidates[0].DisplayName, result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("CONFIRM-FIRST", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("LAUNCH-FIRST", result.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(5, 5)]
    [InlineData(6, 0)]
    public void GetAnnouncingPrompt_WithCandidates_UsesNormativeAmbiguityContract(
        int candidateCount,
        int expectedSpokenCandidateCount)
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppAnnouncingMultiple, ("en", "announce {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppAmbiguityShortIntro, ("en", "matches {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppAmbiguityRefineOrList, ("en", "refine {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("en", "select")),
            CreatePrompt(CatalogDialogPromptIds.AppConfirmation, ("en", "CONFIRM-FIRST {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppLaunch, ("en", "LAUNCH-FIRST {{name}}")));
        var candidates = CreateCandidates(candidateCount);

        var result = FormsCatalogPromptBuilder.GetAnnouncingPrompt(
            promptContext,
            candidates,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal(expectedSpokenCandidateCount, result.ItemTexts.Length);
        Assert.Equal(candidateCount >= 6 ? $"refine {candidateCount}" : $"announce {candidateCount}", result.IntroText);
        Assert.Equal(candidateCount >= 6 ? null : "select", result.TrailingText);
        Assert.DoesNotContain("CONFIRM-FIRST", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("LAUNCH-FIRST", result.Text, StringComparison.Ordinal);
    }

    private static IReadOnlyList<SelectionCandidate<ApplicationInfo>> CreateCandidates(int count)
    {
        var stableNumbers = new[] { 2, 4, 7, 9, 11, 13 };
        return Enumerable.Range(0, count)
            .Select(index => CreateCandidate(
                $"app-{index + 1}",
                $"Application {index + 1} Full Name",
                stableNumbers[index]))
            .ToArray();
    }
}
