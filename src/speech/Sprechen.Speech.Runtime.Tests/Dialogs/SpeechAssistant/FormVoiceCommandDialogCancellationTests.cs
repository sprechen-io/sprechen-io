using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryExpectations;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.ShortFormDialogTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogCancellationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenCancelledDuringFirstField_DoesNotConfirmValue_AndEmitsCancelledTelemetry()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();

        var mdaCatalog = new FixedFormsCatalogDataClient(CreateFormsCatalog());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateShortFormContract());
        var evaluationSession = new EvaluationSession("cancel-session", EvaluationChannel.Voice, "short-form", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        telemetry
            .Setup(t => t.StartSessionAsync("short-form", "short-form", "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluationSession);
        telemetry
            .Setup(t => t.EndSessionAsync(evaluationSession, It.IsAny<EvaluationOutcome>(), It.IsAny<EvaluationTaskCompletion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateAcceptance(evaluationSession));
        ConfigureAcceptedTerminalCommit(telemetry, evaluationSession);
        ConfigureFieldAndCommandTelemetry(telemetry, evaluationSession);
        telemetry
            .Setup(t => t.TrackDestructiveCommandResolved(
                evaluationSession,
                GlobalCommandIds.Cancel,
                true,
                false));
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                evaluationSession,
                It.IsAny<string>(),
                It.IsAny<string>(),
                CommandSignalClass.Clear,
                It.IsAny<string>(),
                It.IsAny<string>(),
                GlobalCommandIds.Cancel));

        await EnqueueUtterancesAsync(speechClient, 2);
        // Im Textfeld benötigt Abbrechen den ausdrücklich gesetzten Befehlsanker.
        speechClient.EnqueueTranscript("befehl abbrechen");
        speechClient.EnqueueTranscript("ja");

        var dialog = CreateDialog(
            messageBus.Signals,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry.Object);

        var result = await dialog.ExecuteAsync(
            "de",
            "short-form",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var calls = tts.Calls.ToArray();
        Assert.StartsWith("Formular ", calls[0].Text);
        calls = calls.Skip(1).ToArray();
        Assert.Equal(4, calls.Length);
        Assert.Equal("Feldgruppe Kontakt.", calls[0].Text);
        Assert.Equal("Feld 1 von 4 heißt Vorname. Oder sagen Sie buchstabieren.", calls[1].Text);
        Assert.Equal("M\u00f6chten Sie wirklich abbrechen? Bitte sagen Sie ja oder nein.", calls[2].Text);
        Assert.Equal("Die Aufgabe wurde abgebrochen.", calls[3].Text);
        Assert.True(result.WasCancelled);

        telemetry.Verify(t => t.TrackGlobalCommand(evaluationSession, "cancel"), Times.Once);
        telemetry.Verify(t => t.TrackDestructiveCommandResolved(
            evaluationSession,
            GlobalCommandIds.Cancel,
            true,
            false), Times.Once);
        telemetry.Verify(t => t.EndSessionAsync(evaluationSession, EvaluationOutcome.Aborted, It.IsAny<EvaluationTaskCompletion>(), It.IsAny<CancellationToken>()), Times.Once);
        telemetry.Verify(t => t.TrackFieldAttempt(evaluationSession, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<int?>()), Times.Never);
        telemetry.Verify(t => t.TrackStateEntry(evaluationSession, "PROMPTING"), Times.Once);
        telemetry.Verify(t => t.TrackStateEntry(evaluationSession, "LISTENING"), Times.Once);
        telemetry.Verify(t => t.TrackStateEntry(evaluationSession, "CONFIRMATION"), Times.Never);
    }

    // Die injizierte Uhr bleibt stehen: Beide Abbruchkommandos liegen damit im selben Fünfsekundenfenster. Nach abgelehnter erster Bestätigung muss der zweite Versuch gesperrt bleiben.
    [Fact]
    public async Task ExecuteAsync_WhenCancelTriggeredTwiceWithinRefractory_BlocksSecondAndRecordsSingleResolution()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(
            CreateCatalogWithSettings(new VoiceDialogSettings { CancelRefractoryMs = 5000 }, CreateOneFieldApplication()));
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateOneFieldContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var clock = new MutableClock(new DateTimeOffset(2026, 2, 8, 21, 0, 0, TimeSpan.Zero));
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 6);
        speechClient.EnqueueTranscript("befehl abbrechen");
        speechClient.EnqueueTranscript("nein");
        speechClient.EnqueueTranscript("befehl abbrechen");
        speechClient.EnqueueTranscript("Max");
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry, clock);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Single(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackDestructiveCommandResolved)
                && call.StringArguments.SequenceEqual([GlobalCommandIds.Cancel, bool.FalseString, bool.FalseString]));

        Assert.Single(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackDestructiveCommandResolved)
                && call.StringArguments.SequenceEqual([GlobalCommandIds.Cancel, bool.FalseString, bool.TrueString]));

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackDestructiveCommandResolved)
                && call.StringArguments.SequenceEqual([GlobalCommandIds.Cancel, bool.TrueString, bool.FalseString]));
    }
}
