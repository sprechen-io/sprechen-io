using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SetAccumulationStrategyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Erkennungshinweise, Rückmeldungen und Ausfälle während der Auswahl.
/// </summary>
[Collection(SetAccumulationStrategyTestCollection.Name)]
public sealed class SetAccumulationStrategyRecognitionTests
{
    [Theory]
    [InlineData("abbrechen")]
    [InlineData("hilfe")]
    [InlineData("xyz")]
    public async Task UnrecognizedOrGlobalCommandInLoop_IsHonouredViaSharedRejectionPath_NotSwallowed(string transcript)
    {
        // Die hier unaktivierten Wörter abbrechen und hilfe werden wie eine unbekannte
        // Auswahl behandelt. Aktivierte globale Befehle sind davon zu unterscheiden.
        var run = await RunAsync(Captures((transcript, 90), ("fertig", 95)), initialTranscript: "email", initialConfidence: 90);

        Assert.Equal("email", run.Result.CapturedTranscript);
        // Geprüft werden die Fehlermeldungen an die Telemetrie und ein angeforderter Ausgabetext.
        run.FormTelemetry.Verify(
            t => t.TrackConstraintViolation(
                It.IsAny<EvaluationSession>(),
                "contactChannels",
                FormVoiceCommandFieldErrorCodes.UnrecognizedInput,
                It.IsAny<string>(),
                TelemetryErrorTriggers.SystemRecognition),
            Times.AtLeastOnce);
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(It.IsAny<EvaluationSession>(), "contactChannels", SetWorkflowRepairEventCodes.UnrecognizedSelection),
            Times.AtLeastOnce);
        Assert.NotEmpty(run.Spoken);
    }

    [Fact]
    public async Task RepeatInLoop_ReadsBackCurrentSelection_NotRoutedToRejection()
    {
        // Wiederholen fordert einen Text mit der bisherigen Auswahl an, ohne den Wert zu ändern.
        var run = await RunAsync(Captures(("wiederholen", 90), ("fertig", 95)), initialTranscript: "email", initialConfidence: 90);

        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.Contains(run.Spoken, line => line.Contains("E-Mail", StringComparison.OrdinalIgnoreCase));
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(It.IsAny<EvaluationSession>(), "contactChannels", SetWorkflowRepairEventCodes.ReadbackSelection),
            Times.AtLeastOnce);
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(It.IsAny<EvaluationSession>(), It.IsAny<string>(), SetWorkflowRepairEventCodes.UnrecognizedSelection),
            Times.Never);
    }

    // Die Aufnahme erhält die Optionsbezeichnungen als Erkennungshinweise
    // für die aktuelle Auswahl.
    [Fact]
    public async Task SetCapture_FeedsOptionDisplayNamesAsKeyterms_OnEachAccumulateTurn()
    {
        SpeechKeyterms? capturedKeyterms = null;
        var formTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose);
        var parser = SetTranscriptCaptureTestSetup.CreateChoiceParser(ContactOptions);

        // Die simulierte Folgeaufnahme liefert fertig und beendet dadurch die Sammlung.
        var speech = SetTranscriptCaptureTestSetup.CreateSpeech((_, onStartListening, keyterms) =>
        {
            capturedKeyterms = keyterms;
            onStartListening();
            return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("fertig", null));
        });

        var service = AccumulationWorkflowServiceTestFactory.CreateSet(formTelemetry.Object, speech.Object, parser);

        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose).Object;
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings(),
            new Mock<IFormVoiceCommandPromptService>(MockBehavior.Loose).Object,
            new Mock<IFormVoiceCommandDialogStateTracker>(MockBehavior.Loose).Object,
            new Mock<IFormDialogRuntime>(MockBehavior.Loose).Object,
            "de");

        await service.CaptureSetTranscriptAsync(
            CreateListeningTurnContext("de", minSelected: 1, ContactOptions, session, telemetry, autoHelp),
            initialTranscript: "email",
            initialConfidencePercent: null,
            CancellationToken.None);

        Assert.NotNull(capturedKeyterms);
        // Die Optionsbezeichnungen stehen zuerst. Hinzu kommen das Verbindungswort und
        // die Auswahlbefehle; die serverseitigen Basisbegriffe werden nicht ergänzt.
        Assert.Equal(new[] { "E-Mail", "Telefon", "SMS" }, capturedKeyterms!.Terms.Take(3));
        Assert.Contains("und", capturedKeyterms.Terms);
        Assert.Contains("übernehmen", capturedKeyterms.Terms);
        Assert.DoesNotContain("abbrechen", capturedKeyterms.Terms);
        Assert.Equal(KeytermComposition.WithoutServerBase, capturedKeyterms.Composition);
    }

    [Fact]
    public async Task RecognizerNeverRecovers_TheRealSetStrategySpeaksTheTruthfulSentence()
    {
        // Der echte Auswahlablauf muss bei wiederholtem Erkennungsausfall
        // den passenden Fehlertext beim Sprachausgabedienst anfordern.
        var run = await RunAsync(
            Captures(RecognizerFault, RecognizerFault, RecognizerFault, RecognizerFault, RecognizerFault),
            initialTranscript: "email",
            initialConfidence: 90);

        // Ohne abgeschlossene Erkennung wird kein erfasster Auswahlwert zurückgegeben.
        Assert.False(run.Result.HasCapturedTranscript);
        Assert.Contains(
            RecoverableCapturePromptTextResolver.GetRecognizerUnavailablePrompt("de", PolitenessLevel.Formal),
            run.Spoken);
    }
}
