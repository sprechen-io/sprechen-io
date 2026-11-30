using System.Collections.Immutable;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogKeyboardModeTests
{
    // Die zugelassene Tastaturanforderung beendet den Sprachdialog mit Feldkennung und Übergabewunsch, ohne das Formular abzusenden.
    [Fact]
    public async Task ExecuteAsync_WhenKeyboardModeIsRequested_DialogEndsWithSilentInputRequest()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Keyboard));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.Queue.EnqueueTranscript("befehl tastatureingabe");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.False(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.True(
            result.IsSilentInputRequested,
            $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("name", result.SilentInputEligibility?.FieldId);

        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.StartsWith("Für dieses Feld ist Spracheingabe deaktiviert.", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("nicht verfügbar", StringComparison.Ordinal));
    }
}
