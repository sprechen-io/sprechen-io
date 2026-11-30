using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestCapture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestDefinition;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestEvidence;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogRuntimeEntryTests))]
public sealed class SelectionDialogRuntimeEvidenceTests
{
    [Theory]
    [InlineData(SelectionDialogCompletionReason.UserCancelled)]
    [InlineData(SelectionDialogCompletionReason.RestartRequested)]
    [InlineData(SelectionDialogCompletionReason.CaptureFaultBudgetExhausted)]
    public async Task ExecuteAsync_WhenListeningStepAppliesSpokenCompletion_TracesTerminalPromptFromAppliedState(
        SelectionDialogCompletionReason completionReason)
    {
        var captureClient = new Mock<ISpeechCaptureClient>(MockBehavior.Strict);
        var recognitionClient = new Mock<ISpeechRecognitionClient>(MockBehavior.Strict);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();
        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                CreateSpeechTurnRunner(captureClient.Object, recognitionClient.Object, textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: (_, _, _, _) => Task.FromResult(
                        new SelectionDialogIntentStep<string>(
                            SelectionDialogPhase.Completed,
                            SelectionDialogCandidateTransition<string>.ClearTerminal(),
                            SelectionDialogPrompt.FromText("terminal-prompt"),
                            completionReason)),
                    createCancelledResult: ProjectCancellationReason),
                initialListeningTranscript: new SpeechTranscript("terminal-command", ConfidencePercent: 98),
                trace: CreateTrace(trace, "terminal-prompt")));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal($"cancelled:{completionReason}", result);
        Assert.Equal(["terminal-prompt"], textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.Equal(
            [
                "catalog-selection event=prompt_scheduled promptId=selection.cancelled promptSha256=" +
                ComputePromptSha256("terminal-prompt"),
                $"catalog-selection event=selection_cancelled reason={completionReason}"
            ],
            trace.Entries
                .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
                .Select(static entry => entry.Message)
                .ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_TracesAppliedSelectionAndScheduledAnnouncementWithoutTranscriptLeak()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();

        capture.SetupRecording();
        capture.SetupRecognition()
            .ReturnsAsync(new SpeechTranscript("private recognized phrase", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: (_, snapshot, _, _) => Task.FromResult(
                        CreateSelectionStep(SelectionDialogPhase.Launch, snapshot, "eins", spokenPrompt: null)),
                    selectedLaunch: CreateLaunch()),
                trace: CreateTrace(trace, "selection-test")));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);

        var evidenceEntries = trace.Entries
            .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
            .ToArray();
        Assert.Equal(
            [
                "catalog-selection event=prompt_scheduled promptId=selection.announce promptSha256=" +
                ComputePromptSha256("announce"),
                "catalog-selection event=candidates_matched candidateIds=[eins]",
                "catalog-selection event=candidate_chosen candidateId=eins",
                "catalog-selection event=selection_launch candidateId=eins"
            ],
            evidenceEntries.Select(static entry => entry.Message).ToArray());
        Assert.All(evidenceEntries, entry =>
        {
            Assert.Equal(SpeechAssistantTraceScope.SelectionDialogRuntime, entry.Scope);
            Assert.Equal(SpeechAssistantTraceLevel.Debug, entry.Level);
        });

        // Das eingespeiste private Transkript darf in keiner hier erfassten Diagnosezeile erscheinen.
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message.Contains("private recognized phrase", StringComparison.Ordinal));
    }
}
