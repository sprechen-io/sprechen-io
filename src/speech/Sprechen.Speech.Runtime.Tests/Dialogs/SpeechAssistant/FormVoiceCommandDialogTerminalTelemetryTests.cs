using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandNavigationTestData;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogTerminalTelemetryTests
{
    [Fact]
    public async Task ExecuteAsync_WhenUsingConcreteTelemetry_EmitsTaskEndWithoutAJudgeableTarget()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateOneFieldContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = CreateTelemetry(
            telemetryLogger);

        await EnqueueUtterancesAsync(speechClient, 3);
        speechClient.Queue.EnqueueTranscript("Max");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus.Signals,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);

        var taskStartEntry = Assert.Single(
            telemetryLogger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "task_start", StringComparison.Ordinal));

        var taskEndEntry = Assert.Single(
            telemetryLogger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "task_end", StringComparison.Ordinal));

        Assert.Equal("one-field", taskStartEntry.Values["task_id"]);
        Assert.Equal("one-field", taskEndEntry.Values["task_id"]);
        Assert.All(telemetryLogger.Entries, entry =>
        {
            Assert.Equal("one-field", entry.Values["task_id"]);
            Assert.Equal("one-field", entry.Values["application_id"]);
        });

        var taskEndData = Assert.IsType<string>(taskEndEntry.Values["data"]);
        using var taskEndJson = JsonDocument.Parse(taskEndData);
        // Dieses Kanalereignis belegt das Absenden, nicht das Erreichen des Aufgabenziels.
        // Ohne zweigliedrige Aufgabenkarte bleibt der Abweichungscode none.
        Assert.Equal("process_submitted", taskEndJson.RootElement.GetProperty("end_state").GetString());
        Assert.Equal(TelemetryMismatchCodes.None, taskEndJson.RootElement.GetProperty("mismatch_code").GetString());
        Assert.Equal(TelemetryCorrectnessBases.LogAndSystemCheck, taskEndJson.RootElement.GetProperty("correctness_basis").GetString());
        Assert.Equal(4, taskEndJson.RootElement.EnumerateObject().Count());

        Assert.DoesNotContain(
            telemetryLogger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "manual_step", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenCancelled_EmitsTaskEndWithoutAReachedTarget()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateOneFieldContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = CreateTelemetry(
            telemetryLogger);

        await EnqueueUtterancesAsync(speechClient, 2);
        // Der Abbruch während der Feldeingabe verwendet den ausdrücklichen Anker befehl.
        speechClient.Queue.EnqueueTranscript("befehl abbrechen");
        speechClient.Queue.EnqueueTranscript("ja");

        var dialog = CreateDialog(
            messageBus.Signals,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasCancelled);

        var taskEnd = GetTaskEndData(telemetryLogger.Entries);
        // not_submitted bezeichnet den Kanalabschluss, unabhängig vom späteren Aufgabenurteil.
        Assert.Equal("not_submitted", taskEnd.GetProperty("end_state").GetString());
    }

    [Fact]
    public async Task ExecuteAsync_WhenReturningToAppSelection_EmitsTaskEndWithoutAReachedTarget()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateSharedVariablesCatalog());
        var mdaFormContracts = new MapMdaFormContractDataClient([CreateSharedVariablesTargetContract()]);
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = CreateTelemetry(
            telemetryLogger);

        await EnqueueUtterancesAsync(speechClient, 1);
        // Das Navigationskommando trägt den konfigurierten Anker Okay; ohne Anker wäre die Äußerung Feldinhalt.
        speechClient.Queue.EnqueueTranscript("Okay andere anwendung");

        var dialog = CreateDialog(
            messageBus.Signals,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "sample.multi",
            formId: "part2",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasAbandoned);
        Assert.Equal(VoiceCommandNavigationKind.BackToAppSelection, result.Navigation);

        var taskEnd = GetTaskEndData(telemetryLogger.Entries);
        // Die Rückkehr zur Auswahl meldet not_submitted, ohne das fachliche Aufgabenurteil festzulegen.
        Assert.Equal("not_submitted", taskEnd.GetProperty("end_state").GetString());
    }
}
