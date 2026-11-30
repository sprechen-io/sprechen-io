using System.Collections.Immutable;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandNavigationTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogDiscoveryTests
{
    private const int DiscoveryDemoSetupRecordingCount = 10;

    [Fact]
    public async Task ExecuteAsync_WhenUsingDiscoveryAndEditCommands_CompletesDiscoveryNavigationAndCorrectionFlow()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var contract = CreateDiscoveryDemoContract();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = CreateTelemetry(
            telemetryLogger);

        await EnqueueUtterancesAsync(speechClient, DiscoveryDemoSetupRecordingCount);
        await EnqueueUtterancesAsync(speechClient, 1);
        speechClient.Queue.EnqueueTranscript("Okay welche feldgruppen");
        speechClient.Queue.EnqueueTranscript("Okay gehe zu notizen");
        speechClient.Queue.EnqueueTranscript("Okay welche felder");
        speechClient.Queue.EnqueueTranscript("Okay gehe zu parkhinweis");
        speechClient.Queue.EnqueueTranscript("garage links");
        speechClient.Queue.EnqueueTranscript("Okay bearbeiten");
        speechClient.Queue.EnqueueTranscript("garage rechts");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("max@example.com");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus.Signals,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry);

        var executionTask = dialog.ExecuteAsync(
            "de",
            contract.ApplicationId,
            formId: contract.FormId,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", tts.Calls.Select(call => call.Text));
            throw new Xunit.Sdk.XunitException(
                $"Dialog execution timed out. RecordCallCount={speechClient.RecordCallCount}, SpeechToTextCallCount={speechClient.SpeechToTextCallCount}, PromptCallCount={tts.Calls.Count}. Prompts={prompts}");
        }

        var result = await executionTask;

        Assert.True(result.WasSubmitted);
        Assert.Equal("garage rechts", result.ValuesByVariableId["parkingNote"]);
        Assert.Equal("max@example.com", result.ValuesByVariableId["email"]);
        Assert.Contains(tts.Calls, call => call.Text.Contains("Es gibt 2 relevante Feldgruppen", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => call.Text.Contains("Notizen", StringComparison.Ordinal) && call.Text.Contains("Kontakt", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => call.Text.Contains("In der Feldgruppe Notizen", StringComparison.Ordinal) && call.Text.Contains("Parkhinweis", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => call.Text.Contains("Bitte nennen Sie den korrigierten Wert.", StringComparison.Ordinal));
        Assert.Contains(tts.Calls, call => call.Text.Contains("Parkhinweis ist garage rechts", StringComparison.Ordinal));

        var taskEnd = GetTaskEndData(telemetryLogger.Entries);
        Assert.Equal("process_submitted", taskEnd.GetProperty("end_state").GetString());
    }
}
