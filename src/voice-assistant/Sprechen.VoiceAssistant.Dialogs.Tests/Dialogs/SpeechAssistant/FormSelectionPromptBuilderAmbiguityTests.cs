using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormSelectionPromptBuilderCandidates;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormSelectionPromptBuilderTestCollection.Name)]
public sealed class FormSelectionPromptBuilderAmbiguityTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void GetAmbiguityPrompt_WithShortCandidateSet_EnumeratesEveryCandidateWithoutConfirmationCue(
        int candidateCount)
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.FormAmbiguityShortIntro, ("en", "matches {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListSelectPrompt, ("en", "select")),
            CreatePrompt(CatalogDialogPromptIds.FormConfirmation, ("en", "CONFIRM-FIRST {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.FormLaunch, ("en", "LAUNCH-FIRST {{name}}")));
        var candidates = CreateCandidates(candidateCount);

        var prompt = FormSelectionPromptBuilder.GetAmbiguityPrompt(
            promptContext,
            candidates,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal($"matches {candidateCount}", prompt.IntroText);
        Assert.Equal(candidateCount, prompt.ItemTexts.Length);
        Assert.Equal("select", prompt.TrailingText);
        foreach (var candidate in candidates)
        {
            Assert.Contains(candidate.DisplayName, prompt.Text, StringComparison.Ordinal);
            Assert.Contains($"item {candidate.StableNumber}", prompt.Text, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("CONFIRM-FIRST", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("LAUNCH-FIRST", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void GetAmbiguityPrompt_WithSixCandidates_OnlyOffersModeledRefinementPath()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.FormAmbiguityRefineOrList, ("en", "refine {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListSelectPrompt, ("en", "select")),
            CreatePrompt(CatalogDialogPromptIds.FormConfirmation, ("en", "CONFIRM-FIRST {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.FormLaunch, ("en", "LAUNCH-FIRST {{name}}")));
        var candidates = CreateCandidates(6);

        var prompt = FormSelectionPromptBuilder.GetAmbiguityPrompt(
            promptContext,
            candidates,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("refine 6", prompt.Text);
        Assert.Equal("refine 6", prompt.IntroText);
        Assert.Empty(prompt.ItemTexts);
        Assert.Null(prompt.TrailingText);
        Assert.DoesNotContain(candidates[0].DisplayName, prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("CONFIRM-FIRST", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("LAUNCH-FIRST", prompt.Text, StringComparison.Ordinal);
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
            CreatePrompt(CatalogDialogPromptIds.FormAnnouncing, ("en", "announce {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.FormAmbiguityShortIntro, ("en", "matches {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.FormAmbiguityRefineOrList, ("en", "refine {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListSelectPrompt, ("en", "select")),
            CreatePrompt(CatalogDialogPromptIds.FormConfirmation, ("en", "CONFIRM-FIRST {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.FormLaunch, ("en", "LAUNCH-FIRST {{name}}")));
        var candidates = CreateCandidates(candidateCount);

        var prompt = FormSelectionPromptBuilder.GetAnnouncingPrompt(
            promptContext,
            candidates,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal(expectedSpokenCandidateCount, prompt.ItemTexts.Length);
        Assert.Equal(candidateCount >= 6 ? $"refine {candidateCount}" : $"announce {candidateCount}", prompt.IntroText);
        Assert.Equal(candidateCount >= 6 ? null : "select", prompt.TrailingText);
        Assert.DoesNotContain("CONFIRM-FIRST", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("LAUNCH-FIRST", prompt.Text, StringComparison.Ordinal);
    }

    private static IReadOnlyList<SelectionCandidate<FormInfo>> CreateCandidates(int count)
    {
        var stableNumbers = new[] { 2, 4, 7, 9, 11, 13 };
        return Enumerable.Range(0, count)
            .Select(index => CreateCandidate(
                $"form-{index + 1}",
                $"Form {index + 1} Full Name",
                stableNumbers[index]))
            .ToArray();
    }
}
