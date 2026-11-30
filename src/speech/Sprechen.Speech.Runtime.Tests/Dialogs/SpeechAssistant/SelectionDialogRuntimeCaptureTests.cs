using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestDefinition;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestEvidence;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestPrompts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogRuntimeEntryTests))]
public sealed class SelectionDialogRuntimeCaptureTests
{
    [Fact]
    public async Task ExecuteAsync_WhenSpeechTurnReturnsRecoverableFailure_SpeaksFailureCueWithoutConsumingNoInputBudget()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();
        await using var worker = capture.CreateWorker();

        capture.SetupRecordingSequence()
            .ReturnsAsync(capture.Utterance)
            .ReturnsAsync(capture.Utterance);
        capture.SetupRecognitionSequence()
            .ThrowsAsync(new InvalidOperationException("synthetic failure"))
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(worker, textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(LaunchRecognizedCandidateAsync, CreateLaunch()),
                trace: CreateTrace(trace, "selection-test")));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            ["announce", "recoverable-failure"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.Contains(
            trace.Entries,
            entry =>
                entry.Level == SpeechAssistantTraceLevel.Warning
                && entry.Message.Contains(SpeechRecognitionBackoffExhaustedException.CodeValue, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenRecoverableFailureOccurs_SpeaksCooperativeRetryCopyAndRepromptsWithoutDeadEnd()
    {
        // Verwendet die echte Katalogrückmeldung für einen behebbaren Erfassungsfehler.
        // Der erste Fehler soll eine erneute Nachfrage ermöglichen, statt die Auswahl zu beenden.
        var cooperativeCopy = RecoverableCapturePromptTextResolver.GetRecoverableFailurePrompt("de");
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await using var worker = capture.CreateWorker();

        capture.SetupRecordingSequence()
            .ReturnsAsync(capture.Utterance)
            .ReturnsAsync(capture.Utterance);
        capture.SetupRecognitionSequence()
            .ThrowsAsync(new InvalidOperationException("synthetic failure"))
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(worker, textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(LaunchRecognizedCandidateAsync, CreateLaunch()),
                prompts: CreatePrompts(recoverableFailurePromptText: cooperativeCopy)));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            ["announce", cooperativeCopy],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        foreach (var alarming in new[] { "technisch", "technical", "Problem", "Fehler", "error" })
        {
            Assert.DoesNotContain(alarming, cooperativeCopy, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ExecuteAsync_WhenRecoverableFailureThenSilencePersists_KeepsRepromptingNeverTimesOut()
    {
        // Technische Fehler und Stille haben getrennte Regeln. Nach einem Fehler und
        // zwei stillen Versuchen muss eine gültige Antwort noch zur Auswahl führen.
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await using var worker = capture.CreateWorker();

        capture.SetupRecordingSequence()
            .ReturnsAsync(capture.Utterance)
            .ThrowsAsync(new NoSpeechDetectedException())
            .ThrowsAsync(new NoSpeechDetectedException())
            .ReturnsAsync(capture.Utterance);
        capture.SetupRecognitionSequence()
            .ThrowsAsync(new InvalidOperationException("synthetic failure"))
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(worker, textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(LaunchRecognizedCandidateAsync, CreateLaunch())));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            ["announce", "recoverable-failure", "no-input", "no-input"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.DoesNotContain("capture-failed", textToSpeechPlayer.Calls.Select(static call => call.Text));
    }

    [Fact]
    public async Task ExecuteAsync_WhenRecognizedPromptlessTurnKeepsListening_SpeaksDedicatedReListenPrompt()
    {
        // Ein erkanntes Kommando ohne eigene Rückmeldung ist kein Fall fehlender Eingabe.
        // Die erneute Aufnahme benötigt deshalb den eigenen Wartehinweis statt der Stilleansage.
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await using var worker = capture.CreateWorker();

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("weiter", 98),
            new SpeechTranscript("eins", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(worker, textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: (transcript, snapshot, _, _) => Task.FromResult(
                        string.Equals(transcript, "weiter", StringComparison.OrdinalIgnoreCase)
                            ? new SelectionDialogIntentStep<string>(
                                SelectionDialogPhase.Listening,
                                SelectionDialogCandidateTransition<string>.RetainAmbiguity(
                                    snapshot.VisibleCandidates),
                                spokenPrompt: null)
                            : CreateSelectionStep(SelectionDialogPhase.Launch, snapshot, transcript, spokenPrompt: null)),
                    selectedLaunch: CreateLaunch())));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        var spoken = textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray();
        Assert.Equal("announce", spoken[0]);
        Assert.Equal("re-listen", spoken[1]);
        Assert.DoesNotContain("no-input", spoken);
    }

    [Fact]
    public async Task ExecuteAsync_WhenListeningRecoverableFailuresPersist_TerminatesWithCaptureFaultReason()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();
        await using var worker = capture.CreateWorker();
        SelectionDialogTurnSnapshot<string>? terminalSnapshot = null;

        capture.SetupRecording();
        capture.SetupRecognitionSequence()
            .ReturnsAsync(new SpeechTranscript("ambiguous", 98))
            .ThrowsAsync(new InvalidOperationException("synthetic failure"))
            .ThrowsAsync(new InvalidOperationException("synthetic failure"));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(worker, textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: (_, snapshot, _, _) => Task.FromResult(
                        new SelectionDialogIntentStep<string>(
                            SelectionDialogPhase.Listening,
                            SelectionDialogCandidateTransition<string>.RetainAmbiguity(
                                snapshot.VisibleCandidates),
                            SelectionDialogPrompt.FromText("ambiguous"))),
                    createCancelledResult: (reason, snapshot) =>
                    {
                        terminalSnapshot = snapshot;
                        return $"cancelled:{reason}";
                    }),
                trace: CreateTrace(trace, "capture-terminal")));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        // MaxRetries 2 begrenzt hier technische Fehler: Nach dem zweiten folgt der Fehlerabschluss.
        // Stille eröffnet ein neues Aufnahmefenster und verbraucht dieses Budget nicht.
        Assert.Equal("cancelled:CaptureFaultBudgetExhausted", result);
        Assert.Equal(
            ["announce", "ambiguous", "recoverable-failure", "capture-failed"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.NotNull(terminalSnapshot);
        Assert.Null(terminalSnapshot.ActiveAmbiguity);
        Assert.Null(terminalSnapshot.SelectedCandidate);
        Assert.Equal(
            [
                "catalog-selection event=prompt_scheduled promptId=selection.announce promptSha256=" +
                ComputePromptSha256("announce"),
                "catalog-selection event=candidates_matched candidateIds=[eins,zwei]",
                "catalog-selection event=prompt_scheduled promptId=selection.listening promptSha256=" +
                ComputePromptSha256("ambiguous"),
                "catalog-selection event=prompt_scheduled promptId=selection.listening promptSha256=" +
                ComputePromptSha256("recoverable-failure"),
                "catalog-selection event=prompt_scheduled promptId=selection.cancelled promptSha256=" +
                ComputePromptSha256("capture-failed"),
                "catalog-selection event=selection_cancelled reason=CaptureFaultBudgetExhausted"
            ],
            trace.Entries
                .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
                .Select(static entry => entry.Message)
                .ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenConfirmationRecoverableFailuresPersist_TerminatesWithCaptureFaultReason()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await using var worker = capture.CreateWorker();
        SelectionDialogTurnSnapshot<string>? terminalSnapshot = null;

        capture.SetupRecording();
        capture.SetupRecognitionSequence()
            .ReturnsAsync(new SpeechTranscript("eins", 98))
            .ThrowsAsync(new InvalidOperationException("synthetic failure"))
            .ThrowsAsync(new InvalidOperationException("synthetic failure"));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(worker, textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: ConfirmRecognizedCandidateAsync,
                    createCancelledResult: (reason, snapshot) =>
                    {
                        terminalSnapshot = snapshot;
                        return $"cancelled:{reason}";
                    })));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        // Auch während der Bestätigung muss der zweite technische Fehler das begrenzte Fehlerbudget beenden.
        Assert.Equal("cancelled:CaptureFaultBudgetExhausted", result);
        Assert.Equal(
            ["announce", "confirmation-initial:eins", "recoverable-failure", "capture-failed"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.NotNull(terminalSnapshot);
        Assert.Null(terminalSnapshot.ActiveAmbiguity);
        Assert.Null(terminalSnapshot.SelectedCandidate);
    }

    [Fact]
    public async Task ExecuteAsync_WhenRecoverableFailureCounterResetsAfterCapture_DoesNotPrematurelyTerminate()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await using var worker = capture.CreateWorker();

        capture.SetupRecording();
        capture.SetupRecognitionSequence()
            .ThrowsAsync(new InvalidOperationException("synthetic failure"))
            .ReturnsAsync(new SpeechTranscript("ack", 98))
            .ThrowsAsync(new InvalidOperationException("synthetic failure"))
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(worker, textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: (transcript, snapshot, _, _) => string.Equals(transcript, "ack", StringComparison.Ordinal)
                        ? Task.FromResult(new SelectionDialogIntentStep<string>(
                            SelectionDialogPhase.Listening,
                            SelectionDialogCandidateTransition<string>.Preserve(),
                            SelectionDialogPrompt.FromText("ack-prompt")))
                        : Task.FromResult(CreateSelectionStep(
                            SelectionDialogPhase.Launch,
                            snapshot,
                            transcript,
                            spokenPrompt: null)),
                    selectedLaunch: CreateLaunch())));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        // Ein brauchbares Transkript zwischen technischen Fehlern setzt deren Zähler zurück;
        // der zweite einzelne Fehler darf deshalb noch keinen Fehlerabschluss erzeugen.
        Assert.Equal("selected:eins", result);
        Assert.Equal(
            ["announce", "recoverable-failure", "ack-prompt", "recoverable-failure"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenListeningSilenceExceedsRetryBudget_KeepsRepromptingAndNeverTimesOut()
    {
        // Drei stille Versuche bei MaxRetries 2 müssen jeweils eine neue Frage erlauben;
        // das technische Fehlerbudget darf dadurch nicht erschöpft werden.
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecordingSequence()
            .ThrowsAsync(new NoSpeechDetectedException())
            .ThrowsAsync(new NoSpeechDetectedException())
            .ThrowsAsync(new NoSpeechDetectedException())
            .ReturnsAsync(capture.Utterance);
        capture.SetupRecognition()
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(LaunchRecognizedCandidateAsync, CreateLaunch())));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            ["announce", "no-input", "no-input", "no-input"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.DoesNotContain("capture-failed", textToSpeechPlayer.Calls.Select(static call => call.Text));
    }
}
