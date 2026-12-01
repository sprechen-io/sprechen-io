using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionRuntimeOwnerClosureFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SelectionDialogCommonIntentResolverTests
{
    [Fact]
    public void CommonPromptIntentResolver_WhenListRequested_ReturnsFreshInventoryPrompt()
    {
        var matcher = CreateStringMatcher();
        var initial = matcher.CreateSnapshot(["alpha", "beta"], SelectionRevision.Initial);
        var visible = initial.Retain([initial.Candidates[1]]);
        var turn = new SelectionDialogTurnSnapshot<string>(
            initial,
            visible,
            activeAmbiguity: null,
            selectedCandidate: null,
            selectedResolutionKind: null);
        var resolver = new SelectionDialogCommonPromptIntentResolver<string>(
            buildListPrompt: candidates => SelectionDialogPrompt.FromText(
                $"list:{string.Join(",", candidates.Select(candidate => candidate.DisplayName))}"),
            buildCancelPrompt: () => SelectionDialogPrompt.FromText("cancel"),
            buildHelpPrompt: () => SelectionDialogPrompt.FromText("help"));

        var result = resolver.TryResolve(
            new SelectionDialogCommonIntentParseResult(SelectionDialogCommonIntent.List),
            turn,
            lastPrompt: null);

        Assert.NotNull(result);
        Assert.True(result.Handled);
        Assert.Equal(SelectionDialogPhase.Listening, result.Step.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.VisibleReplacement, result.Step.CandidateTransition.Kind);
        var replacement = Assert.IsType<SelectionCandidateSnapshot<string>>(
            result.Step.CandidateTransition.Snapshot);
        Assert.Equal(["alpha", "beta"], replacement.Candidates.Select(candidate => candidate.Item));
        Assert.Equal([1, 2], replacement.Candidates.Select(candidate => candidate.StableNumber));
        Assert.Equal(turn.Revision.Next(), replacement.Revision);
        Assert.Equal("list:alpha,beta", result.Step.SpokenPrompt?.Text);
    }

    [Fact]
    public async Task CommonSelectionIntentResolver_WhenNameMatches_UsesTransitionOwner()
    {
        var transitionCalls = 0;
        var matcher = CreateStringMatcher();
        var turn = CreateStringTurnSnapshot(matcher, ["alpha", "beta"]);
        var resolver = new SelectionDialogCommonSelectionIntentResolver<string>(
            buildInvalidNumberPrompt: max => SelectionDialogPrompt.FromText($"invalid:{max}"),
            buildListPrompt: candidates => SelectionDialogPrompt.FromText(
                $"list:{string.Join(',', candidates.Select(candidate => candidate.StableNumber))}"),
            buildAmbiguityPrompt: candidates => SelectionDialogPrompt.FromText(
                $"ambiguous:{string.Join(',', candidates.Select(candidate => candidate.DisplayName))}"),
            buildNoMatchPrompt: name => SelectionDialogPrompt.FromText($"no-match:{name}"),
            matcher,
            transitionAfterSelectionAsync: (selected, resolutionKind, _) =>
            {
                transitionCalls++;
                Assert.Equal("alpha", selected.Item);
                Assert.Equal(SelectionCandidateResolutionKind.PartialName, resolutionKind);
                return Task.FromResult(new SelectionDialogIntentStep<string>(
                    SelectionDialogPhase.Confirming,
                    SelectionDialogCandidateTransition<string>.SelectUnique(selected, resolutionKind),
                    SelectionDialogPrompt.FromText("confirm:alpha")));
            });

        var result = await resolver.TryResolveAsync(
            new SelectionDialogCommonIntentParseResult(SelectionDialogCommonIntent.SelectByName, TargetName: "alp"),
            turn,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, transitionCalls);
        Assert.True(result.Handled);
        Assert.Equal(SelectionDialogPhase.Confirming, result.Step.NextPhase);
        Assert.Equal("alpha", result.Step.SelectedCandidate?.Item);
        Assert.Equal(SelectionCandidateResolutionKind.PartialName, result.Step.CandidateTransition.ResolutionKind);
        Assert.Equal("confirm:alpha", result.Step.SpokenPrompt?.Text);
    }

    [Fact]
    public async Task CommonSelectionIntentResolver_WhenNumberIsOutOfRange_ReturnsInvalidNumberPrompt()
    {
        var matcher = CreateStringMatcher();
        var turn = CreateStringTurnSnapshot(matcher, ["one", "two"]);
        var resolver = new SelectionDialogCommonSelectionIntentResolver<string>(
            buildInvalidNumberPrompt: max => SelectionDialogPrompt.FromText($"invalid:{max}"),
            buildListPrompt: candidates => SelectionDialogPrompt.FromText(
                $"list:{string.Join(',', candidates.Select(candidate => candidate.StableNumber))}"),
            buildAmbiguityPrompt: candidates => SelectionDialogPrompt.FromText(
                $"ambiguous:{string.Join(',', candidates.Select(candidate => candidate.DisplayName))}"),
            buildNoMatchPrompt: name => SelectionDialogPrompt.FromText($"no-match:{name}"),
            matcher,
            transitionAfterSelectionAsync: (_, _, _) => throw new InvalidOperationException("Selection should not transition."));

        var result = await resolver.TryResolveAsync(
            new SelectionDialogCommonIntentParseResult(SelectionDialogCommonIntent.SelectByNumber, Number: 3),
            turn,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Handled);
        Assert.Equal(SelectionDialogPhase.Listening, result.Step.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.Preservation, result.Step.CandidateTransition.Kind);
        Assert.Equal("invalid:2", result.Step.SpokenPrompt?.Text);
    }

    private static SelectionDialogTurnSnapshot<string> CreateStringTurnSnapshot(
        SelectionCandidateMatcher<string> matcher,
        IReadOnlyList<string> items)
        => CreateTurnSnapshot(matcher.CreateSnapshot(items, SelectionRevision.Initial));
}
