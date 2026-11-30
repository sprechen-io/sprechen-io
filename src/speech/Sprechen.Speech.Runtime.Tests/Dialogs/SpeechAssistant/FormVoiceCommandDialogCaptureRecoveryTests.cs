using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.Runtime.Tests.Testing;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandCaptureRecoveryScenario;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogCaptureRecoveryTests
{
    [Fact]
    public async Task ExecuteAsync_WhenNoInputOnce_RepromptsAndEmitsRepairTelemetry()
    {
        var evaluationSession = new EvaluationSession("repair-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = FormVoiceCommandDialogTelemetryExpectations.CreateSingleFieldRepairTelemetry(evaluationSession);

        var scenario = await ArrangeSingleFieldCaptureAsync(
            new VoiceDialogSettings { MaxRetries = 0 },
            telemetry.Object,
            script => EnqueueSingleFieldRecoveryAsync(
                script, _ => Task.FromException<CapturedSpeechAudio>(new NoSpeechDetectedException()), fieldAudio: [1, 2]));

        var result = await scenario.ExecuteAsync();

        AssertSingleFieldRepairCompleted(scenario, result);

        telemetry.Verify(t => t.TrackFieldAttempt(evaluationSession, "name", "voice", false, It.IsAny<int?>()), Times.Once);
        telemetry.Verify(t => t.TrackConstraintViolation(
            evaluationSession,
            "name",
            "no_speech_detected",
            "warning",
            TelemetryErrorTriggers.SystemRecognition), Times.Once);
        telemetry.Verify(t => t.TrackRepairAttempt(evaluationSession, "name", "no_speech_detected"), Times.Once);
        telemetry.Verify(t => t.TrackFieldAttempt(evaluationSession, "name", "voice", true, It.IsAny<int?>()), Times.Once);
        telemetry.Verify(t => t.TrackGlobalCommand(evaluationSession, It.Is<string>(c => c != "submit")), Times.Never);
    }

    // Die echte Sprachdienstkomposition mit eingespeisten Transkripten muss für Bestätigung ShortConfirmation, sonst Listening verwenden; der Test misst keine Mikrofonaufnahme.
    [Fact]
    public async Task ExecuteAsync_ValueReadbackConfirmTurn_ArmsShortConfirmationNotListening()
    {
        var evaluationSession = new EvaluationSession("confirm-mode-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        telemetry
            .Setup(t => t.StartSessionAsync("one-field", "one-field", "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluationSession);

        var scenario = await ArrangeSingleFieldCaptureAsync(
            new VoiceDialogSettings { MaxRetries = 0 },
            telemetry.Object,
            async script =>
            {
                await EnqueuePcmUtterancesAsync(script, 1, "Max");
                await EnqueuePcmUtterancesAsync(script, 1, "übernehmen");
                await EnqueuePcmUtterancesAsync(script, 1, "absenden");
            });

        var result = await scenario.ExecuteAsync();

        Assert.True(result.WasSubmitted);
        Assert.Equal(
            [
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.Listening,
            ],
            scenario.SpeechClient.RecordModes);
    }

    // Ein gestörter oder beendeter Audiostrom soll zur erneuten Feldabfrage führen, ohne das Formular aufzugeben.
    // capture_interrupted beschreibt den technischen Fehler; daraus folgt nicht, dass die Person nichts gesprochen hat.
    [Theory]
    [InlineData("stream-stalled")]
    [InlineData("session-ended")]
    public async Task ExecuteAsync_WhenCaptureStreamStallsOrSessionEnds_StaysInFieldAndRepromptsWithoutAbandoning(
        string recoverableCaptureFailureKind)
    {
        Exception recoverableCaptureFailure = recoverableCaptureFailureKind switch
        {
            "stream-stalled" => new SpeechCaptureStreamStalledException(),
            "session-ended" => new SpeechCaptureSessionEndedException(),
            _ => throw new ArgumentOutOfRangeException(nameof(recoverableCaptureFailureKind)),
        };

        var evaluationSession = new EvaluationSession("stall-recovery-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = FormVoiceCommandDialogTelemetryExpectations.CreateSingleFieldRepairTelemetry(evaluationSession);

        var scenario = await ArrangeSingleFieldCaptureAsync(
            new VoiceDialogSettings { MaxRetries = 0 },
            telemetry.Object,
            script => EnqueueSingleFieldRecoveryAsync(
                script, _ => Task.FromException<CapturedSpeechAudio>(recoverableCaptureFailure), fieldAudio: [1, 2]));

        var result = await scenario.ExecuteAsync();

        Assert.True(result.WasSubmitted);
        Assert.Equal(4, scenario.SpeechClient.RecordCallCount);
        Assert.Equal(3, scenario.SpeechClient.SpeechToTextCallCount);

        var calls = scenario.TextToSpeech.Calls.Skip(1).ToArray();
        Assert.Equal(6, calls.Length);
        AssertSingleFieldRepairPrompts(calls);

        telemetry.Verify(t => t.TrackFieldAttempt(evaluationSession, "name", "voice", false, It.IsAny<int?>()), Times.Once);
        telemetry.Verify(t => t.TrackConstraintViolation(
            evaluationSession,
            "name",
            "capture_interrupted",
            "warning",
            TelemetryErrorTriggers.SystemRecognition), Times.Once);
        telemetry.Verify(t => t.TrackRepairAttempt(evaluationSession, "name", "capture_interrupted"), Times.Once);
        telemetry.Verify(t => t.TrackNoSpeechDetected(evaluationSession, It.IsAny<string>()), Times.Never);
        telemetry.Verify(t => t.TrackFieldAttempt(evaluationSession, "name", "voice", true, It.IsAny<int?>()), Times.Once);
        telemetry.Verify(t => t.TrackGlobalCommand(evaluationSession, It.Is<string>(c => c != "submit")), Times.Never);
    }

    // Ein Fehler bei der Bestätigung in Gruppe 2 darf weder den Wert aus Gruppe 1 noch den gerade erkannten Auswahlwert verlieren.
    [Fact]
    public async Task ExecuteAsync_WhenRecoverableFaultAtGroupBoundaryEnumConfirmation_StaysInFormAndPreservesCommittedGroup()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        telemetry
            .Setup(t => t.StartSessionAsync("boundary-form", "boundary-form", "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EvaluationSession("boundary-session", EvaluationChannel.Voice, "boundary-form", "form-1"));

        var scenario = await ArrangeGroupBoundaryCaptureAsync(
            telemetry.Object,
            async script =>
            {
                await EnqueuePcmRecordingsAsync(script, 3);
                await script.EnqueueRecordStepAsync(_ => Task.FromException<CapturedSpeechAudio>(new SpeechCaptureStreamStalledException()));
                await EnqueuePcmUtterancesAsync(script, 1, "max@example.com", "übernehmen", "buch", "übernehmen");
                await EnqueuePcmUtterancesAsync(script, 1, "absenden");
            });

        var result = await scenario.ExecuteWithTimeoutAsync("Boundary-enum", includeSpeechToTextCallCount: true);

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", scenario.TextToSpeech.Calls.Select(call => call.Text))}");
        Assert.Equal("max@example.com", result.ValuesByVariableId["email"]);
        Assert.Equal("buch", result.ValuesByVariableId["productCategory"]);
    }

    // Aufnahmefehler dürfen den Ziffernpuffer nicht vorzeitig abschließen. Nach der Wiederholung müssen auch die später genannten Ziffern enthalten sein.
    [Theory]
    [InlineData("stream-stalled")]
    public async Task ExecuteAsync_WhenRecoverableFaultDuringDigitsCapture_StaysInFieldAndCommitsTheWholeValue(
        string recoverableCaptureFailureKind)
    {
        // Die Fehler verbrauchen Wiederholungsversuche, aber nicht die einmalige Nachfrage bei tatsächlicher Pause.
        var scenario = await ArrangeDigitsCaptureAsync(
            script => EnqueueInputModeRecoveryScriptAsync(
                script,
                recoverableCaptureFailureKind,
                [
                    "befehl ziffernmodus",
                    "eins zwei drei",
                    "vier funf sechs",
                    "weiter",
                    "übernehmen"
                ],
                closingTranscript: "absenden"));

        var result = await scenario.ExecuteWithTimeoutAsync("Digits-capture recoverable-fault");

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", scenario.TextToSpeech.Calls.Select(call => call.Text))}");
        Assert.Equal("123456", result.ValuesByVariableId["name"]);
    }

    // Aufnahmefehler beim Buchstabieren müssen den bisherigen Puffer erhalten, bis weitere Zeichen und der ausdrückliche Abschluss folgen.
    [Theory]
    [InlineData("stream-stalled")]
    public async Task ExecuteAsync_WhenRecoverableFaultDuringSpellingCapture_StaysInFieldAndCommitsTheWholeValue(
        string recoverableCaptureFailureKind)
    {
        var scenario = await ArrangeSpellingCaptureAsync(
            script => EnqueueInputModeRecoveryScriptAsync(
                script,
                recoverableCaptureFailureKind,
                [
                    "befehl buchstabieren an",
                    "a wie anton b wie berta drei",
                    "c wie caesar",
                    "fertig",
                    "übernehmen"
                ],
                closingTranscript: "absenden"));

        var result = await scenario.ExecuteWithTimeoutAsync("Spelling-capture recoverable-fault");

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", scenario.TextToSpeech.Calls.Select(call => call.Text))}");
        Assert.Equal("ab3c", result.ValuesByVariableId["name"]);
    }

    // Erschöpfte Aufnahmeversuche verwerfen den Ziffernteilwert. Die nächste Feldabfrage muss einen vollständigen neuen Wert erhalten.
    [Fact]
    public async Task ExecuteAsync_WhenRecognizerNeverRecoversDuringDigitsCapture_ReAsksTheFieldAndNeverCommitsThePartialValue()
    {
        var recoverableFaultStep = CreateRecoverableCaptureFaultStep("stream-stalled");

        var scenario = await ArrangeDigitsCaptureAsync(
            async script =>
            {
                await EnqueuePcmRecordingsAsync(script, 2);
                await script.EnqueueRecordStepAsync(recoverableFaultStep);
                await script.EnqueueRecordStepAsync(recoverableFaultStep);
                await script.EnqueueRecordStepAsync(recoverableFaultStep);
                await script.EnqueueRecordStepAsync(recoverableFaultStep);
                await EnqueuePcmUtterancesAsync(
                    script,
                    6,
                    "befehl ziffernmodus",
                    "eins zwei drei",
                    "befehl ziffernmodus",
                    "sieben acht neun",
                    "weiter",
                    "übernehmen",
                    "absenden");
            });

        var result = await scenario.ExecuteWithTimeoutAsync("Dead-recognizer digits");

        var spoken = string.Join(" || ", scenario.TextToSpeech.Calls.Select(call => call.Text));
        Assert.True(result.WasSubmitted, $"Prompts={spoken}");

        Assert.DoesNotContain("Name ist 1 2 3", spoken, StringComparison.Ordinal);

        // Vor dem Neustart muss der Zifferndienst eine technische Fehlermeldung anfordern, damit die Person nicht von einer Fortsetzung des verworfenen Puffers ausgeht.
        Assert.Contains(
            RecoverableCapturePromptTextResolver.GetRecognizerUnavailablePrompt("de", PolitenessLevel.Formal),
            spoken,
            StringComparison.Ordinal);
        Assert.Equal("789", result.ValuesByVariableId["name"]);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCatalogMaxRetriesIsZero_DoesNotRetryRecordingAndReprompts()
    {
        var evaluationSession = new EvaluationSession("retry-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = FormVoiceCommandDialogTelemetryExpectations.CreateSingleFieldRepairTelemetry(evaluationSession);
        var scenario = await ArrangeSingleFieldCaptureAsync(
            new VoiceDialogSettings { MaxRetries = 0 },
            telemetry.Object,
            script => EnqueueSingleFieldRecoveryAsync(
                script, _ => Task.FromException<CapturedSpeechAudio>(new NoSpeechDetectedException()), fieldAudio: [1]),
            useNoOpMessageBus: true);

        var result = await scenario.ExecuteAsync();

        AssertSingleFieldRepairCompleted(scenario, result);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCatalogNoInputTimeoutReached_CancelsRecordingAndReprompts()
    {
        var evaluationSession = new EvaluationSession("timeout-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = FormVoiceCommandDialogTelemetryExpectations.CreateSingleFieldRepairTelemetry(evaluationSession);
        var scenario = await ArrangeSingleFieldCaptureAsync(
            new VoiceDialogSettings
            {
                NoInputTimeoutMs = (int)SpeechInputTestTimeouts.SchedulerSafeNoInputTimeout.TotalMilliseconds,
                MaxRetries = 0
            },
            telemetry.Object,
            // NoSpeechDetectedException simuliert die abgelaufene Anfangsstillefrist; der Test misst deren Dauer nicht.
            script => EnqueueSingleFieldRecoveryAsync(
                script, _ => throw new NoSpeechDetectedException(), fieldAudio: [1]),
            useNoOpMessageBus: true);

        var executionTask = scenario.ExecuteAsync();

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        Assert.Same(executionTask, completedTask);

        var result = await executionTask;

        AssertSingleFieldRepairCompleted(scenario, result);
    }

    private static void AssertSingleFieldRepairCompleted(
        FormVoiceCommandCaptureRecoveryScenario scenario,
        VoiceCommandDialogResult result)
    {
        Assert.True(result.WasSubmitted);

        Assert.Equal(4, scenario.SpeechClient.RecordCallCount);
        Assert.Equal(3, scenario.SpeechClient.SpeechToTextCallCount);

        var calls = scenario.TextToSpeech.Calls.ToArray();
        Assert.StartsWith("Formular ", calls[0].Text);
        calls = calls.Skip(1).ToArray();
        Assert.Equal(6, calls.Length);
        Assert.Equal("Feldgruppe Main.", calls[0].Text);
        AssertSingleFieldRepairPrompts(calls);
    }

    private static void AssertSingleFieldRepairPrompts((string Text, string LanguageCode, double SpeechRate)[] calls)
    {
        Assert.Equal("Feld 1 von 1 heißt Name. Oder sagen Sie buchstabieren.", calls[1].Text);
        Assert.Equal("Feld 1 von 1 heißt Name.", calls[2].Text);
        Assert.Equal("Name ist Max. Zum Übernehmen sagen Sie übernehmen. Zum Korrigieren sagen Sie ändern oder buchstabieren.", calls[3].Text);
        Assert.Equal(FormDialogFlowPromptTextResolver.GetFormClosingReviewPrompt("de", PolitenessLevel.Formal), calls[4].Text);
        Assert.Equal("Das Formular wurde abgesendet.", calls[5].Text);
    }
}
