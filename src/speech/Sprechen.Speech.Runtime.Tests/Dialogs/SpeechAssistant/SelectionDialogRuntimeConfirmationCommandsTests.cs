using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestDefinition;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestPrompts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogRuntimeEntryTests))]
public sealed class SelectionDialogRuntimeConfirmationCommandsTests
{
    [Fact]
    public async Task ExecuteAsync_WhenConfirmationIsMetWithSilence_NeverTracesFabricatedDecisionInputs()
    {
        // Ohne Spracherkennung liegt kein Konfidenzwert vor. Eine spätere Bestätigung
        // darf dafür nicht einen erfundenen Messwert 0 anzeigen.
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();

        capture.SetupRecordingSequence()
            .ReturnsAsync(capture.Utterance)
            .ThrowsAsync(new NoSpeechDetectedException())
            .ReturnsAsync(capture.Utterance);
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("ja", 96));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(ConfirmRecognizedCandidateAsync, CreateLaunch()),
                trace: CreateTrace(trace, "selection-silence")));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        var confirmationLines = trace.Entries
            .Select(static entry => entry.Message)
            .Where(static message => message.StartsWith("catalog-selection event=confirmation_", StringComparison.Ordinal))
            .ToArray();
        Assert.NotEmpty(confirmationLines);
        Assert.All(
            confirmationLines,
            message => Assert.DoesNotContain(" confidence=0 ", message, StringComparison.Ordinal));
        Assert.All(
            confirmationLines,
            message => Assert.Contains(" confidence=", message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenSilenceRepeatsInExplicitStage_PreservesStageAndRepairBudget()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecordingSequence()
            .ReturnsAsync(capture.Utterance)
            .ReturnsAsync(capture.Utterance)
            .ThrowsAsync(new NoSpeechDetectedException())
            .ThrowsAsync(new NoSpeechDetectedException())
            .ThrowsAsync(new NoSpeechDetectedException())
            .ReturnsAsync(capture.Utterance);
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("ja", 64),
            new SpeechTranscript("eins", 65));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(ConfirmRecognizedCandidateAsync, CreateLaunch())));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            [
                "announce",
                "confirmation-initial:eins",
                "confirmation-explicit:1:eins",
                "confirmation-repeat:eins",
                "confirmation-repeat:eins",
                "confirmation-repeat:eins"
            ],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.DoesNotContain(
            "confirmation-repair-exhausted:eins",
            textToSpeechPlayer.Calls.Select(static call => call.Text));
    }

    [Fact]
    public async Task ExecuteAsync_WhenHelpThenRepeatDuringConfirmation_SpeaksContextualHelpThenReplaysStagePrompt()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("hilfe", 98),
            new SpeechTranscript("wiederholen", 98),
            new SpeechTranscript("ja", 85));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(ConfirmRecognizedCandidateAsync, CreateLaunch())));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            [
                "announce",
                "confirmation-initial:eins",
                "confirmation-help:Initial:1:eins",
                "confirmation-initial:eins"
            ],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenListIsRequestedDuringConfirmation_SpeaksInitialInventoryThenReplaysStagePrompt()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        SelectionConfirmationPromptRequest<string>? listRequest = null;

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("refine", 98),
            new SpeechTranscript("zwei", 98),
            new SpeechTranscript("liste", 98),
            new SpeechTranscript("ja", 85));

        var definition = CreateDefinition(
            capture.CreateTurnRunner(textToSpeechPlayer),
            ["eins", "zwei", "drei"],
            outcomes: CreateOutcomes(
                onListeningInputAsync: (transcript, snapshot, _, _) =>
                {
                    if (string.Equals(transcript, "refine", StringComparison.Ordinal))
                    {
                        var refined = snapshot.VisibleCandidates.Revise(
                            snapshot.Revision.Next(),
                            snapshot.VisibleCandidates.Where(
                                candidate => !string.Equals(candidate.Item, "eins", StringComparison.Ordinal)));
                        return Task.FromResult(
                            new SelectionDialogIntentStep<string>(
                                SelectionDialogPhase.Listening,
                                SelectionDialogCandidateTransition<string>.ReplaceVisible(refined),
                                SelectionDialogPrompt.FromText("refined")));
                    }

                    return Task.FromResult(
                        CreateSelectionStep(
                            SelectionDialogPhase.Confirming,
                            snapshot,
                            transcript,
                            spokenPrompt: null));
                },
                selectedLaunch: CreateLaunch()),
            prompts: CreatePrompts(
                onConfirmationPromptRequest: request =>
                {
                    if (request.Kind == SelectionConfirmationPromptKind.ActiveStageList)
                    {
                        listRequest = request;
                    }
                }));
        var runtime = new SelectionDialogRuntime<string, string>(definition);

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:zwei", result);
        var retainedListRequest = Assert.IsType<SelectionConfirmationPromptRequest<string>>(listRequest);
        Assert.Same(definition.Settings.InitialCandidates, retainedListRequest.RetainedCandidates);
        Assert.Equal(
            ["1:eins", "2:zwei", "3:drei"],
            retainedListRequest.RetainedCandidates
                .Select(candidate => $"{candidate.StableNumber}:{candidate.DisplayName}")
                .ToArray());
        Assert.Equal(
            [
                "announce",
                "refined",
                "confirmation-initial:zwei",
                "confirmation-list:1:eins|2:zwei|3:drei confirmation-initial:zwei"
            ],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }
}
