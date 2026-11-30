using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionDialogTransitionTestInputs;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogLaunchTransitionTests))]
public sealed class SelectionDialogConfirmationTransitionTests
{
    [Fact]
    public async Task FormsCatalogPolicy_WhenConfirmationIsRequired_ReturnsConfirmingWithSelectedApplication()
    {
        var selectedItem = new ApplicationInfo("app", "Sample App", "Sample", ["tag"]);
        var selected = SelectionCandidate<ApplicationInfo>.Create(
            selectedItem,
            selectedItem.Id,
            selectedItem.DisplayName,
            stableNumber: 1,
            SelectionRevision.Initial);

        var result = await EvaluateCatalogTransitionAsync(
            selected,
            SelectionCandidateResolutionKind.ExactName,
            ConfirmationPolicy.Always);

        Assert.Equal(SelectionDialogPhase.Confirming, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.UniqueSelection, result.CandidateTransition.Kind);
        Assert.Same(selected, result.SelectedCandidate);
        Assert.Same(selectedItem, result.CandidateTransition.Candidate?.Item);
        Assert.Equal(SelectionCandidateResolutionKind.ExactName, result.CandidateTransition.ResolutionKind);
        Assert.Null(result.SpokenPrompt);
    }

    [Theory]
    [InlineData(SelectionCandidateResolutionKind.PartialName)]
    [InlineData(SelectionCandidateResolutionKind.Identifier)]
    public async Task FormsCatalogPolicy_WhenResolutionIsUncertain_ConfirmsEvenWhenPolicyNever(
        SelectionCandidateResolutionKind resolutionKind)
    {
        var selected = CreateApplicationCandidate();

        var result = await EvaluateCatalogTransitionAsync(selected, resolutionKind, ConfirmationPolicy.Never);

        AssertConfirmingSelection(result, selected, resolutionKind);
    }

    [Theory]
    [InlineData(SelectionCandidateResolutionKind.PartialName)]
    [InlineData(SelectionCandidateResolutionKind.Identifier)]
    public async Task FormSelectionPolicy_WhenResolutionIsUncertain_ConfirmsEvenWhenPolicyNever(
        SelectionCandidateResolutionKind resolutionKind)
    {
        var selected = CreateFormCandidate();

        var result = await EvaluateFormTransitionAsync(selected, resolutionKind, ConfirmationPolicy.Never);

        AssertConfirmingSelection(result, selected, resolutionKind);
    }

    private static void AssertConfirmingSelection<TSelection>(
        SelectionDialogIntentStep<TSelection> result,
        SelectionCandidate<TSelection> selected,
        SelectionCandidateResolutionKind resolutionKind)
        where TSelection : class
    {
        Assert.Equal(SelectionDialogPhase.Confirming, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.UniqueSelection, result.CandidateTransition.Kind);
        Assert.Same(selected, result.CandidateTransition.Candidate);
        Assert.Equal(resolutionKind, result.CandidateTransition.ResolutionKind);
        Assert.Null(result.SpokenPrompt);
    }
}
