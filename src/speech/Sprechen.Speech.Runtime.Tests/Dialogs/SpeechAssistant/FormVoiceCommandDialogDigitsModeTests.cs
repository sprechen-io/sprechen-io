using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogDigitsModeTests
{
    // Die Ziffernblöcke 123 und 45 werden gesammelt; das Löschen des letzten Blocks muss den Wert 123 für die Bestätigung zurücklassen.
    // funf ist hier die normalisierte Fixtureform von fünf.
    [Fact]
    public async Task ExecuteAsync_WhenDigitsModeWithCorrection_CapturesCorrectedDigitValue()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateDigitFriendlyInputModeContract(InputModes.Voice, InputModes.Digits));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        // Sieben Aufnahmen sind vorgesehen; eine unerwartete achte würde auf weitere Eingabe warten.
        await EnqueueUtterancesAsync(speechClient, 7);
        speechClient.Queue.EnqueueTranscript("befehl ziffernmodus");
        speechClient.Queue.EnqueueTranscript("eins zwei drei");
        speechClient.Queue.EnqueueTranscript("vier funf");
        speechClient.Queue.EnqueueTranscript("letzten Block löschen");
        speechClient.Queue.EnqueueTranscript("weiter");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal(7, speechClient.RecordCallCount);
        Assert.Equal("123", result.ValuesByVariableId["name"]);

        Assert.Contains(tts.Calls, call => call.Text == "Ziffernmodus aktiv.");

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Digits, TelemetryInputModeTriggers.ExplicitCommand]));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains(InputModes.Digits)
                && call.StringArguments.Contains(bool.TrueString));
    }

    // Eine bevorzugte Zifferneingabe ist noch keine Zulassung. Ohne passenden Feldtyp muss der Modus unverändert bleiben und die Ablehnung auf Tastatureingabe verweisen.
    [Fact]
    public async Task ExecuteAsync_WhenDigitsCommandIsDeniedForTheFieldType_ModeStaysVoiceAndDialogContinues()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Digits));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 10);
        speechClient.Queue.EnqueueTranscript("befehl ziffernmodus");
        speechClient.Queue.EnqueueTranscript("Max");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Contains(
            tts.Calls,
            call => call.Text == "Dieser Eingabemodus ist für dieses Feld nicht verfügbar. Sie können die Tastatur nutzen.");
        Assert.DoesNotContain(tts.Calls, call => call.Text == "Ziffernmodus aktiv.");

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains(InputModeAdmissionErrorCodes.InputModeUnavailable));
        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.Contains(InputModes.Digits));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains(InputModes.Voice)
                && call.StringArguments.Contains(bool.TrueString));
    }
}
