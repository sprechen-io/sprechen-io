using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogLiteralModeTests
{
    // Im wörtlichen Modus bleibt unverankertes weiter Feldinhalt und darf weder ein Kommando noch eine Ablehnungsansage auslösen.
    // Nur vier Aufnahmen sind bereitgestellt: Moduswechsel, Wert, Bestätigung und Absenden. Eine unerwartete weitere Aufnahme würde auf Eingabe warten.
    [Fact]
    public async Task ExecuteAsync_WhenLiteralModeActive_CapturesCommandWordAsValueUntilLiteralOff()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Literal));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.Queue.EnqueueTranscript("befehl wörtlich an");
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
        Assert.Equal(4, speechClient.RecordCallCount);

        Assert.Equal("weiter", result.ValuesByVariableId["name"], ignoreCase: true);

        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Wörtlichmodus", StringComparison.Ordinal) && call.Text.Contains("blockiert", StringComparison.Ordinal));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Literal, TelemetryInputModeTriggers.ExplicitCommand]));

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Next));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains("name")
                && call.StringArguments.Contains(bool.TrueString));
    }

    // Wörtliche Eingabe ohne Anker bleibt vollständig erhalten, auch wenn sie eingabe enthält. Verankerte Kommandos werden gesondert geprüft.
    [Theory]
    [InlineData("weiter", "weiter")]
    [InlineData("eingabe weiter", "eingabe weiter")]
    public async Task ExecuteAsync_WhenLiteralModeActive_CapturesUtteranceAsValue(
        string spokenUtterance,
        string expectedStoredValue)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Literal));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.Queue.EnqueueTranscript("befehl wörtlich an");
        speechClient.Queue.EnqueueTranscript(spokenUtterance);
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
        Assert.Equal(4, speechClient.RecordCallCount);
        Assert.Equal(expectedStoredValue, result.ValuesByVariableId["name"], ignoreCase: true);

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Next));
    }

    // Auch im wörtlichen Modus führen Okay oder befehl vor weiter zum Kommando statt zur Wertübernahme.
    [Theory]
    [InlineData("okay weiter")]
    [InlineData("befehl weiter")]
    public async Task ExecuteAsync_WhenLiteralModeActive_AnchoredOrPrefixedCommandExecutesInsteadOfCapture(
        string commandUtterance)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Literal));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 3);
        speechClient.Queue.EnqueueTranscript("befehl wörtlich an");
        speechClient.Queue.EnqueueTranscript(commandUtterance);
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
        Assert.Equal(2, speechClient.RecordCallCount);

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Next));

        Assert.False(
            result.ValuesByVariableId.TryGetValue("name", out var stored)
                && stored.Contains("weiter", StringComparison.OrdinalIgnoreCase),
            $"The anchored command must not be captured as the literal field value; stored='{stored}'.");
    }

    // Ein ausdrücklich verankerter Ausstieg beendet den wörtlichen Modus. Anschließend wird der normale Sprachwert Max übernommen.
    [Theory]
    [InlineData("befehl wörtlich aus")]
    [InlineData("befehl literal aus")]
    public async Task ExecuteAsync_WhenLiteralModeActive_LiteralOffExitsAndRestoresCommandBehavior(
        string exitUtterance)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Literal));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 5);
        speechClient.Queue.EnqueueTranscript("befehl wörtlich an");
        speechClient.Queue.EnqueueTranscript(exitUtterance);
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

        Assert.True(result.WasSubmitted);
        Assert.Equal(5, speechClient.RecordCallCount);

        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Literal, TelemetryInputModeTriggers.ExplicitCommand]));
        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Literal, InputModes.Voice, TelemetryInputModeTriggers.ExplicitCommand]));
    }
}
