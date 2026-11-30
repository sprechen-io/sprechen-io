using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestDefinition;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft getrennte Abläufe für Stille vor Sprachbeginn, leere Erkennungsergebnisse und
/// unpassenden Text. Stille erhält einen Hinweis; ein erstes leeres Ergebnis führt
/// zur erneuten Aufnahme, nichtleerer Text zur Prüfung seiner Handlungsabsicht.
/// </summary>
public sealed class SelectionNoInputRouteOwnershipTests
{
    [Fact]
    public async Task ExecuteAsync_WhenTranscriptIsWhitespace_SilentlyReArms_WithoutPromptOrIntentHandling()
    {
        // Ein reines Leerraumergebnis trägt RecognizedAsEmpty und führt ohne neue Ansage
        // oder Prüfung einer Handlungsabsicht zur nächsten Aufnahme.
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await using var worker = capture.CreateWorker();

        capture.SetupRecording();
        capture.SetupRecognitionSequence()
            .ReturnsAsync(new SpeechTranscript("   ", 98))
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        var intentHandlerInvocations = 0;
        var runtime = CreateRuntime(
            capture.CreateTurnRunner(worker, textToSpeechPlayer),
            (transcript, snapshot, _, _) =>
            {
                intentHandlerInvocations++;
                return Task.FromResult(
                    CreateSelectionStep(SelectionDialogPhase.Launch, snapshot, transcript, spokenPrompt: null));
            });

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(1, intentHandlerInvocations);
        Assert.Equal(
            ["announce"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenCaptureIsGenuineSilence_RoutesToNoInput_NeverToIntentHandling()
    {
        // Stille vor einem erfassten Sprachsegment verlangt den Hinweis auf fehlende Eingabe und keine Prüfung einer Handlungsabsicht.
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await using var worker = capture.CreateWorker();

        capture.SetupRecordingSequence()
            .ThrowsAsync(new NoSpeechDetectedException())
            .ReturnsAsync(capture.Utterance);
        capture.SetupRecognition()
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        var intentHandlerInvocations = 0;
        var runtime = CreateRuntime(
            capture.CreateTurnRunner(worker, textToSpeechPlayer),
            (transcript, snapshot, _, _) =>
            {
                intentHandlerInvocations++;
                return Task.FromResult(
                    CreateSelectionStep(SelectionDialogPhase.Launch, snapshot, transcript, spokenPrompt: null));
            });

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(1, intentHandlerInvocations);
        Assert.Equal(
            ["announce", "no-input"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenTranscriptIsNonBlankUnmatched_DoesNotFallThroughToNoInput()
    {
        // Nichtleerer, unbekannter Text erhält seine eigene Nichtverstehensrückmeldung, keine Meldung fehlender Eingabe.
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await using var worker = capture.CreateWorker();

        capture.SetupRecording();
        capture.SetupRecognitionSequence()
            .ReturnsAsync(new SpeechTranscript("quark", 98))
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        var runtime = CreateRuntime(
            capture.CreateTurnRunner(worker, textToSpeechPlayer),
            (transcript, snapshot, _, _) => Task.FromResult(
                string.Equals(transcript, "quark", StringComparison.OrdinalIgnoreCase)
                    ? new SelectionDialogIntentStep<string>(
                        SelectionDialogPhase.Listening,
                        SelectionDialogCandidateTransition<string>.RetainAmbiguity(
                            snapshot.VisibleCandidates),
                        SelectionDialogPrompt.FromText("unrecognized"))
                    : CreateSelectionStep(SelectionDialogPhase.Launch, snapshot, transcript, spokenPrompt: null)));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        var spoken = textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray();
        Assert.Equal(["announce", "unrecognized"], spoken);
        Assert.DoesNotContain("no-input", spoken);
    }

    private static SelectionDialogRuntime<string, string> CreateRuntime(
        SelectionDialogSpeechTurnRunner speech,
        Func<string, SelectionDialogTurnSnapshot<string>, SelectionDialogPrompt?, CancellationToken, Task<SelectionDialogIntentStep<string>>> onListeningInputAsync)
        => new(CreateDefinition(
            speech,
            ["eins", "zwei"],
            outcomes: CreateOutcomes(
                onListeningInputAsync: onListeningInputAsync,
                selectedLaunch: CreateLaunch(),
                onConfirmInputAsync: (_, _) => Task.FromResult(
                    new SelectionDialogCommonIntentParseResult(SelectionDialogCommonIntent.Help))),
            prompts: SelectionDialogRuntimeTestPrompts.CreatePrompts(confirmationPromptText: "confirmation")));
}
