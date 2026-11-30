using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionDialogTransitionTestInputs;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionRuntimeOwnerClosureFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogLaunchTransitionTests))]
public sealed class SelectionDialogLaunchTransitionTests
{
    [Theory]
    [InlineData(ConfirmationPolicy.Never)]
    [InlineData(ConfirmationPolicy.Ambiguous)]
    public async Task FormsCatalogPolicy_WhenStableNumberIsDeterministic_LaunchesWithoutConfirmation(
        ConfirmationPolicy confirmationPolicy)
    {
        var selected = CreateApplicationCandidate();

        var result = await new FormsCatalogSelectionTransitionPolicy(new SelectionConfirmationPolicyEvaluator())
            .EvaluateAsync(
                selected,
                SelectionCandidateResolutionKind.StableNumber,
                confirmationPolicy,
                CreatePromptContext(),
                PolitenessLevel.Formal,
                "en",
                CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Launch, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.UniqueSelection, result.CandidateTransition.Kind);
        Assert.Same(selected, result.CandidateTransition.Candidate);
        Assert.Equal(SelectionCandidateResolutionKind.StableNumber, result.CandidateTransition.ResolutionKind);
        Assert.Null(result.SpokenPrompt);
    }

    [Theory]
    [InlineData(ConfirmationPolicy.Never)]
    [InlineData(ConfirmationPolicy.Ambiguous)]
    public async Task FormSelectionPolicy_WhenStableNumberIsDeterministic_LaunchesWithoutConfirmation(
        ConfirmationPolicy confirmationPolicy)
    {
        var selected = CreateFormCandidate();
        var context = CreateFormTransitionContext(confirmationPolicy);

        var result = await new FormSelectionTransitionPolicy(new SelectionConfirmationPolicyEvaluator())
            .EvaluateAsync(
                selected,
                SelectionCandidateResolutionKind.StableNumber,
                context,
                CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Launch, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.UniqueSelection, result.CandidateTransition.Kind);
        Assert.Same(selected, result.CandidateTransition.Candidate);
        Assert.Equal(SelectionCandidateResolutionKind.StableNumber, result.CandidateTransition.ResolutionKind);
        Assert.Null(result.SpokenPrompt);
    }

    [Fact]
    public async Task FormSelectionListeningInputRoute_WhenDomainTransitionLaunches_PreservesDecision()
    {
        // Die allgemeine Auswahlregel bewertet die Konfidenz. Diese Route wertet
        // die Eingabe aus und übernimmt den vom Absichtshandler gelieferten Übergang.
        var (route, session, intentHandler, candidates) = CreateFormListeningTurn();

        var result = await route.ProcessAsync(
            session,
            intentHandler,
            "Formular",
            candidates,
            lastPrompt: null,
            CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Launch, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.UniqueSelection, result.CandidateTransition.Kind);
        Assert.NotNull(result.CandidateTransition.Candidate);
        Assert.Null(result.SpokenPrompt);
    }
}
