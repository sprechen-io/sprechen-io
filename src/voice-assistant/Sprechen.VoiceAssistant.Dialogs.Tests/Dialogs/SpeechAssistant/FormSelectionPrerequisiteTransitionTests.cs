using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionDialogTransitionTestInputs;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogLaunchTransitionTests))]
public sealed class FormSelectionPrerequisiteTransitionTests
{
    [Fact]
    public async Task FormSelectionPolicy_WhenPrerequisiteIsMissing_ReturnsListeningWithPrerequisitePrompt()
    {
        var context = new FormSelectionTransitionContext(
            ConfirmationPolicy.Never,
            completedFormIds: new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            formNamesById: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["first"] = "First Form"
            },
            CreatePromptContext(
                CatalogPromptModelFixture.CreatePrompt(
                    CatalogDialogPromptIds.FormPrerequisitesNotMet,
                    ("en", "{{name}} requires {{missingPrerequisites}} first."))),
            PolitenessLevel.Formal,
            "en");
        var selected = SelectionCandidate<FormInfo>.Create(
            new FormInfo("target", "Target Form", ["first"]),
            "target",
            "Target Form",
            stableNumber: 2,
            SelectionRevision.Initial);

        var result = await new FormSelectionTransitionPolicy(new SelectionConfirmationPolicyEvaluator())
            .EvaluateAsync(
                selected,
                SelectionCandidateResolutionKind.ExactName,
                context,
                CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Listening, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.InitialReset, result.CandidateTransition.Kind);
        Assert.Null(result.CandidateTransition.Candidate);
        Assert.NotNull(result.SpokenPrompt);
        Assert.Contains("First Form", result.SpokenPrompt.Text, StringComparison.Ordinal);
    }
}
