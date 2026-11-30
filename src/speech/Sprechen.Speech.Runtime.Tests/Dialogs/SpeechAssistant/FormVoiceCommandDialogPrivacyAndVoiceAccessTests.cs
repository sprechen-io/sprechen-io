using System.Collections.Immutable;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogPrivacyContracts;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogPrivacyAndVoiceAccessTests
{
    private const string SensitiveSentinel = "SENSITIVE-E2E-7F3A9C21-4B62-44D0-A913-0E2E5C0FFEE1";

    // Am einzigen Feld ohne Spracheingabe soll die Ablehnung einmal erscheinen. Danach wartet der Dialog neutral auf Kommandos; eingespeiste Stille darf keine Nichtverstehensmeldung auslösen.
    [Fact]
    public async Task ExecuteAsync_WhenOnlyFieldIsVoiceForbidden_DenialOnceThenCommandParkReachesCancel()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateSingleForbiddenFieldContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 8);
        speechClient.Queue.EnqueueNoSpeechDetected();
        speechClient.Queue.EnqueueTranscript("befehl abbrechen");
        speechClient.Queue.EnqueueTranscript("ja");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasCancelled, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");

        Assert.Equal(
            1,
            tts.Calls.Count(call => call.Text.StartsWith(
                "Für dieses Feld ist Spracheingabe deaktiviert.",
                StringComparison.Ordinal)));

        Assert.Contains(
            tts.Calls,
            call => call.Text.StartsWith("Ich warte auf einen Befehl.", StringComparison.Ordinal));
        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.Contains("nicht verstanden", StringComparison.Ordinal));
        Assert.Equal(
            1,
            telemetry.Calls.Count(call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains("name")));
    }

    // In diesem sensiblen Feld erlaubt die modellierte Eingaberegel direktes Buchstabieren. Die spätere Zustimmung zum Vorlesen ist davon unabhängig.
    [Fact]
    public async Task ExecuteAsync_WhenSpellingCommandOnSensitiveField_NoConsentQuestionAndOneSpellingTurnOpens()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateConsentGatedVoiceFirstContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 10);
        speechClient.Queue.EnqueueTranscript("befehl buchstabieren");
        speechClient.Queue.EnqueueTranscript("anton");
        speechClient.Queue.EnqueueTranscript("fertig");
        speechClient.Queue.EnqueueTranscript("nein");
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
        Assert.Equal("a", result.ValuesByVariableId["secret"]);

        var prompts = tts.Calls.Select(call => call.Text).ToArray();
        Assert.DoesNotContain(
            prompts,
            text => text.StartsWith("Dieses Feld ist vertraulich.", StringComparison.Ordinal));
        Assert.Single(
            prompts,
            text => text.StartsWith("Buchstabiermodus aktiv.", StringComparison.Ordinal));
        Assert.DoesNotContain(
            prompts,
            text => text.StartsWith("Buchstabieren Sie weiter", StringComparison.Ordinal));
        Assert.DoesNotContain(prompts, text => text.Contains("nicht verfügbar", StringComparison.Ordinal));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.Contains(InputModes.Spelling));
    }

    // Die Eingaberegel erlaubt die Mikrofonaufnahme dieses sensiblen Feldes; nach abgelehnter Vorlesezustimmung folgt eine maskierte Bestätigung.
    [Fact]
    public async Task ExecuteAsync_WhenSensitiveFieldIsCaptured_NoConsentQuestionSoundsAndValueCommits()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateConsentGatedContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 8);
        speechClient.Queue.EnqueueTranscript("g wie gustav");
        speechClient.Queue.EnqueueTranscript("fertig");
        speechClient.Queue.EnqueueTranscript("nein");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var executionTask = dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", tts.Calls.Select(call => call.Text));
            throw new Xunit.Sdk.XunitException(
                $"Sensitive-field dialog timed out. RecordCallCount={speechClient.RecordCallCount}, Prompts={prompts}");
        }

        var result = await executionTask;

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.False(string.IsNullOrWhiteSpace(result.ValuesByVariableId["secret"]));

        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.StartsWith("Dieses Feld ist vertraulich.", StringComparison.Ordinal));
        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.StartsWith("In Ordnung. Sie können den Wert", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("nicht verfügbar", StringComparison.Ordinal));
    }

    // Das erste Feld ohne Spracheingabe wird einmal erklärt und übersprungen. Der nächste gesprochene Wert gehört zum zweiten Feld.
    [Fact]
    public async Task ExecuteAsync_WhenVoiceInputForbiddenFieldIsDeniedOnce_DialogAdvancesWithoutRecording()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateForbiddenThenTextContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 8);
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

        Assert.Equal(
            1,
            tts.Calls.Count(call => call.Text.StartsWith(
                "Für dieses Feld ist Spracheingabe deaktiviert.",
                StringComparison.Ordinal)));
        Assert.Equal(
            1,
            telemetry.Calls.Count(call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains("name")));
    }
    // Nach abgelehnter Vorlesezustimmung darf der Wert weder in den angeforderten Ansagen noch in den hier aufgezeichneten Telemetrie- und Protokollargumenten erscheinen.
    [Fact]
    public async Task ExecuteAsync_WhenSensitiveReadbackDeclined_MasksValueAndNeverLeaksToTelemetryOrLogs()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateReadbackOptInContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.Queue.EnqueueTranscript(SensitiveSentinel);
        speechClient.Queue.EnqueueTranscript("nein");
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
        var storedValue = result.ValuesByVariableId["secret"];
        Assert.False(string.IsNullOrWhiteSpace(storedValue));

        Assert.DoesNotContain(tts.Calls, call => ContainsSensitive(call.Text, storedValue));

        AssertSensitiveAbsentFromForbiddenSinks(telemetry, telemetryLogger, storedValue);
    }

    // Ausdrückliche Vorlesezustimmung erlaubt den Wert im TTS-Aufruf. Die hier erfassten Telemetrie- und Protokollargumente müssen weiterhin ohne ihn bleiben.
    [Fact]
    public async Task ExecuteAsync_WhenSensitiveReadbackOptedIn_SpeaksValueButNeverLeaksToTelemetryOrLogs()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateReadbackOptInContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 4);
        speechClient.Queue.EnqueueTranscript(SensitiveSentinel);
        speechClient.Queue.EnqueueTranscript("ja");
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
        var storedValue = result.ValuesByVariableId["secret"];
        Assert.False(string.IsNullOrWhiteSpace(storedValue));

        Assert.Contains(tts.Calls, call => ContainsSensitive(call.Text, storedValue));

        AssertSensitiveAbsentFromForbiddenSinks(telemetry, telemetryLogger, storedValue);
    }
    private static bool ContainsSensitive(string text, string storedValue)
        => text.Contains(SensitiveSentinel, StringComparison.OrdinalIgnoreCase)
            || text.Contains(storedValue, StringComparison.Ordinal);

    private static void AssertSensitiveAbsentFromForbiddenSinks(
        RecordingEvaluationTelemetry telemetry,
        StructuredCapturingLogger<EvaluationTelemetry> telemetryLogger,
        string storedValue)
    {
        // Prüft alle aufgezeichneten Stringargumente der Telemetrie auf den sensiblen Wert.
        Assert.DoesNotContain(telemetry.StringArguments, argument => ContainsSensitive(argument, storedValue));

        // Prüft außerdem die Stringdarstellung jedes Werts der strukturierten Studienprotokolle, einschließlich der JSON-Nutzlast.
        var logFragments = telemetryLogger.Entries
            .SelectMany(entry => entry.Values.Values.Select(value => value?.ToString() ?? string.Empty))
            .ToArray();
        Assert.DoesNotContain(logFragments, fragment => ContainsSensitive(fragment, storedValue));
    }
}
