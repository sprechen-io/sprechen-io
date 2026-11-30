using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.Runtime.Tests.Testing;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogCaptureRecoveryTests
{
    [Fact]
    public async Task ExecuteAsync_WhenNoInputOnce_RepromptsAndEmitsRepairTelemetry()
    {
        var scenario = FormVoiceCommandCaptureRecoveryScenario.CreateSingleField(
            new VoiceDialogSettings { MaxRetries = 0 });
        var speechClient = scenario.SpeechClient;
        var tts = scenario.TextToSpeech;
        var evaluationSession = new EvaluationSession("repair-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = FormVoiceCommandDialogTelemetryExpectations.CreateSingleFieldRepairTelemetry(evaluationSession);

        await speechClient.EnqueueRecordStepAsync(_ => Task.FromException<CapturedSpeechAudio>(new NoSpeechDetectedException()));
        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");

        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("absenden");

        var result = await scenario.ExecuteAsync(telemetry.Object);

        Assert.True(result.WasSubmitted);
        Assert.Equal(4, speechClient.RecordCallCount);
        Assert.Equal(3, speechClient.SpeechToTextCallCount);

        var calls = tts.Calls.ToArray();
        Assert.StartsWith("Formular ", calls[0].Text);
        calls = calls.Skip(1).ToArray();
        Assert.Equal(6, calls.Length);
        Assert.Equal("Feldgruppe Main.", calls[0].Text);
        Assert.Equal("Feld 1 von 1 heißt Name. Oder sagen Sie buchstabieren.", calls[1].Text);
        Assert.Equal("Feld 1 von 1 heißt Name.", calls[2].Text);
        Assert.Equal("Name ist Max. Zum Übernehmen sagen Sie übernehmen. Zum Korrigieren sagen Sie ändern oder buchstabieren.", calls[3].Text);
        Assert.Equal(FormDialogFlowPromptTextResolver.GetFormClosingReviewPrompt("de", PolitenessLevel.Formal), calls[4].Text);
        Assert.Equal("Das Formular wurde abgesendet.", calls[5].Text);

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
        var scenario = FormVoiceCommandCaptureRecoveryScenario.CreateSingleField(
            new VoiceDialogSettings { MaxRetries = 0 });
        var speechClient = scenario.SpeechClient;
        var evaluationSession = new EvaluationSession("confirm-mode-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        telemetry
            .Setup(t => t.StartSessionAsync("one-field", "one-field", "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluationSession);

        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("Max");
        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("übernehmen");
        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("absenden");

        var result = await scenario.ExecuteAsync(telemetry.Object);

        Assert.True(result.WasSubmitted);
        Assert.Equal(
            [
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.Listening,
            ],
            speechClient.RecordModes);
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

        var scenario = FormVoiceCommandCaptureRecoveryScenario.CreateSingleField(
            new VoiceDialogSettings { MaxRetries = 0 });
        var speechClient = scenario.SpeechClient;
        var tts = scenario.TextToSpeech;
        var evaluationSession = new EvaluationSession("stall-recovery-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = FormVoiceCommandDialogTelemetryExpectations.CreateSingleFieldRepairTelemetry(evaluationSession);

        await speechClient.EnqueueRecordStepAsync(_ => Task.FromException<CapturedSpeechAudio>(recoverableCaptureFailure));
        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");

        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("absenden");

        var result = await scenario.ExecuteAsync(telemetry.Object);

        Assert.True(result.WasSubmitted);
        Assert.Equal(4, speechClient.RecordCallCount);
        Assert.Equal(3, speechClient.SpeechToTextCallCount);

        var calls = tts.Calls.Skip(1).ToArray();
        Assert.Equal(6, calls.Length);
        Assert.Equal("Feld 1 von 1 heißt Name. Oder sagen Sie buchstabieren.", calls[1].Text);
        Assert.Equal("Feld 1 von 1 heißt Name.", calls[2].Text);
        Assert.Equal("Name ist Max. Zum Übernehmen sagen Sie übernehmen. Zum Korrigieren sagen Sie ändern oder buchstabieren.", calls[3].Text);
        Assert.Equal(FormDialogFlowPromptTextResolver.GetFormClosingReviewPrompt("de", PolitenessLevel.Formal), calls[4].Text);
        Assert.Equal("Das Formular wurde abgesendet.", calls[5].Text);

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
        var scenario = FormVoiceCommandCaptureRecoveryScenario.CreateAtGroupBoundary();
        var speechClient = scenario.SpeechClient;
        var tts = scenario.TextToSpeech;
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        telemetry
            .Setup(t => t.StartSessionAsync("boundary-form", "boundary-form", "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EvaluationSession("boundary-session", EvaluationChannel.Voice, "boundary-form", "form-1"));

        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();
        await speechClient.EnqueueRecordStepAsync(_ => Task.FromException<CapturedSpeechAudio>(new SpeechCaptureStreamStalledException()));
        await scenario.EnqueuePcmRecordingAsync();

        speechClient.EnqueueTranscript("max@example.com");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("buch");
        speechClient.EnqueueTranscript("übernehmen");

        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("absenden");

        var result = await scenario.ExecuteWithTimeoutAsync(telemetry.Object, "Boundary-enum", includeSpeechToTextCallCount: true);

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("max@example.com", result.ValuesByVariableId["email"]);
        Assert.Equal("buch", result.ValuesByVariableId["productCategory"]);
    }

    // Aufnahmefehler dürfen den Ziffernpuffer nicht vorzeitig abschließen. Nach der Wiederholung müssen auch die später genannten Ziffern enthalten sein.
    [Theory]
    [InlineData("stream-stalled")]
    public async Task ExecuteAsync_WhenRecoverableFaultDuringDigitsCapture_StaysInFieldAndCommitsTheWholeValue(
        string recoverableCaptureFailureKind)
    {
        var scenario = FormVoiceCommandCaptureRecoveryScenario.CreateForDigits();
        var speechClient = scenario.SpeechClient;
        var tts = scenario.TextToSpeech;
        var telemetry = FormVoiceCommandCaptureRecoveryScenario.CreateRecordingTelemetry();

        var recoverableFaultStep = CreateRecoverableCaptureFaultStep(recoverableCaptureFailureKind);

        // Die Fehler verbrauchen Wiederholungsversuche, aber nicht die einmalige Nachfrage bei tatsächlicher Pause.
        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();
        await speechClient.EnqueueRecordStepAsync(recoverableFaultStep);
        await speechClient.EnqueueRecordStepAsync(recoverableFaultStep);
        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();

        speechClient.EnqueueTranscript("befehl ziffernmodus");
        speechClient.EnqueueTranscript("eins zwei drei");
        speechClient.EnqueueTranscript("vier funf sechs");
        speechClient.EnqueueTranscript("weiter");
        speechClient.EnqueueTranscript("übernehmen");

        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("absenden");

        var result = await scenario.ExecuteWithTimeoutAsync(telemetry, "Digits-capture recoverable-fault");

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("123456", result.ValuesByVariableId["name"]);
    }

    // Aufnahmefehler beim Buchstabieren müssen den bisherigen Puffer erhalten, bis weitere Zeichen und der ausdrückliche Abschluss folgen.
    [Theory]
    [InlineData("stream-stalled")]
    public async Task ExecuteAsync_WhenRecoverableFaultDuringSpellingCapture_StaysInFieldAndCommitsTheWholeValue(
        string recoverableCaptureFailureKind)
    {
        var scenario = FormVoiceCommandCaptureRecoveryScenario.CreateForSpelling();
        var speechClient = scenario.SpeechClient;
        var tts = scenario.TextToSpeech;
        var telemetry = FormVoiceCommandCaptureRecoveryScenario.CreateRecordingTelemetry();

        var recoverableFaultStep = CreateRecoverableCaptureFaultStep(recoverableCaptureFailureKind);

        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();
        await speechClient.EnqueueRecordStepAsync(recoverableFaultStep);
        await speechClient.EnqueueRecordStepAsync(recoverableFaultStep);
        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();

        speechClient.EnqueueTranscript("befehl buchstabieren an");
        speechClient.EnqueueTranscript("a wie anton b wie berta drei");
        speechClient.EnqueueTranscript("c wie caesar");
        speechClient.EnqueueTranscript("fertig");
        speechClient.EnqueueTranscript("übernehmen");

        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("absenden");

        var result = await scenario.ExecuteWithTimeoutAsync(telemetry, "Spelling-capture recoverable-fault");

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("ab3c", result.ValuesByVariableId["name"]);
    }

    // Erschöpfte Aufnahmeversuche verwerfen den Ziffernteilwert. Die nächste Feldabfrage muss einen vollständigen neuen Wert erhalten.
    [Fact]
    public async Task ExecuteAsync_WhenRecognizerNeverRecoversDuringDigitsCapture_ReAsksTheFieldAndNeverCommitsThePartialValue()
    {
        var scenario = FormVoiceCommandCaptureRecoveryScenario.CreateForDigits();
        var speechClient = scenario.SpeechClient;
        var tts = scenario.TextToSpeech;
        var telemetry = FormVoiceCommandCaptureRecoveryScenario.CreateRecordingTelemetry();

        var recoverableFaultStep = CreateRecoverableCaptureFaultStep("stream-stalled");

        await scenario.EnqueuePcmRecordingAsync();
        await scenario.EnqueuePcmRecordingAsync();
        await speechClient.EnqueueRecordStepAsync(recoverableFaultStep);
        await speechClient.EnqueueRecordStepAsync(recoverableFaultStep);
        await speechClient.EnqueueRecordStepAsync(recoverableFaultStep);
        await speechClient.EnqueueRecordStepAsync(recoverableFaultStep);
        for (var i = 0; i < 6; i++)
        {
            await scenario.EnqueuePcmRecordingAsync();
        }

        speechClient.EnqueueTranscript("befehl ziffernmodus");
        speechClient.EnqueueTranscript("eins zwei drei");
        speechClient.EnqueueTranscript("befehl ziffernmodus");
        speechClient.EnqueueTranscript("sieben acht neun");
        speechClient.EnqueueTranscript("weiter");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var result = await scenario.ExecuteWithTimeoutAsync(telemetry, "Dead-recognizer digits");

        var spoken = string.Join(" || ", tts.Calls.Select(call => call.Text));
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
        var scenario = FormVoiceCommandCaptureRecoveryScenario.CreateSingleField(
            new VoiceDialogSettings { MaxRetries = 0 }, useNoOpMessageBus: true);
        var speechClient = scenario.SpeechClient;
        await speechClient.EnqueueRecordStepAsync(_ => Task.FromException<CapturedSpeechAudio>(new NoSpeechDetectedException()));
        await EnqueueNameAndConfirmationAsync(speechClient);

        var evaluationSession = new EvaluationSession("retry-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = FormVoiceCommandDialogTelemetryExpectations.CreateSingleFieldRepairTelemetry(evaluationSession);

        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("absenden");

        var result = await scenario.ExecuteAsync(telemetry.Object);

        AssertSingleFieldRepairCompleted(scenario, result);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCatalogNoInputTimeoutReached_CancelsRecordingAndReprompts()
    {
        var scenario = FormVoiceCommandCaptureRecoveryScenario.CreateSingleField(
            new VoiceDialogSettings
            {
                NoInputTimeoutMs = (int)SpeechInputTestTimeouts.SchedulerSafeNoInputTimeout.TotalMilliseconds,
                MaxRetries = 0
            },
            useNoOpMessageBus: true);
        var speechClient = scenario.SpeechClient;
        // NoSpeechDetectedException simuliert die abgelaufene Anfangsstillefrist; der Test misst deren Dauer nicht.
        await speechClient.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());
        await EnqueueNameAndConfirmationAsync(speechClient);

        var evaluationSession = new EvaluationSession("timeout-session", EvaluationChannel.Voice, "one-field", "form-1");
        var telemetry = FormVoiceCommandDialogTelemetryExpectations.CreateSingleFieldRepairTelemetry(evaluationSession);

        await scenario.EnqueuePcmRecordingAsync();
        speechClient.EnqueueTranscript("absenden");

        var executionTask = scenario.ExecuteAsync(telemetry.Object);

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        Assert.Same(executionTask, completedTask);

        var result = await executionTask;

        AssertSingleFieldRepairCompleted(scenario, result);
    }
    private static async Task EnqueueNameAndConfirmationAsync(ScriptedSpeechInputClient speechClient)
    {
        await speechClient.EnqueueRecordStepAsync(_ => Task.FromResult(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1 } })));
        await speechClient.EnqueueRecordStepAsync(_ => Task.FromResult(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1 } })));
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");
    }

    private static void AssertSingleFieldRepairCompleted(
        FormVoiceCommandCaptureRecoveryScenario scenario,
        VoiceCommandDialogResult result)
    {
        var speechClient = scenario.SpeechClient;
        var tts = scenario.TextToSpeech;
        Assert.True(result.WasSubmitted);

        Assert.Equal(4, speechClient.RecordCallCount);
        Assert.Equal(3, speechClient.SpeechToTextCallCount);

        var calls = tts.Calls.ToArray();
        Assert.StartsWith("Formular ", calls[0].Text);
        calls = calls.Skip(1).ToArray();
        Assert.Equal(6, calls.Length);
        Assert.Equal("Feldgruppe Main.", calls[0].Text);
        Assert.Equal("Feld 1 von 1 heißt Name. Oder sagen Sie buchstabieren.", calls[1].Text);
        Assert.Equal("Feld 1 von 1 heißt Name.", calls[2].Text);
        Assert.Equal("Name ist Max. Zum Übernehmen sagen Sie übernehmen. Zum Korrigieren sagen Sie ändern oder buchstabieren.", calls[3].Text);
        Assert.Equal(FormDialogFlowPromptTextResolver.GetFormClosingReviewPrompt("de", PolitenessLevel.Formal), calls[4].Text);
        Assert.Equal("Das Formular wurde abgesendet.", calls[5].Text);
    }
}
