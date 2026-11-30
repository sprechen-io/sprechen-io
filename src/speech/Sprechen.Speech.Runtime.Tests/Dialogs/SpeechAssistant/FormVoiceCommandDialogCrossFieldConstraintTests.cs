using System.Collections.Immutable;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogCrossFieldConstraintTests
{
    [Fact]
    public async Task ExecuteAsync_WhenCrossFieldCompareVariablesViolated_RejectsAndRepromptsFocusedField()
    {
        var contract = FormVoiceCommandDialogDateOrderContract.Create();

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        // Ein Enddatum vor dem Beginn verletzt die feldübergreifende Bedingung; die Korrektur muss nur das Endfeld erneut abfragen.
        await EnqueueUtterancesAsync(speechClient, 7);
        speechClient.Queue.EnqueueTranscript("2026-04-10");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("2026-04-01");
        speechClient.Queue.EnqueueTranscript("2026-04-20");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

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
                $"Cross-field dialog timed out. Prompts={prompts}");
        }

        var result = await executionTask;

        Assert.True(result.WasSubmitted);
        Assert.Equal("2026-04-20", result.ValuesByVariableId["endDate"]);

        var violationCall = Assert.Single(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains("form.dateOrder"));
        Assert.Contains("endDateField", violationCall.StringArguments);

        // Die Feldbezeichnung steht in der Orientierungszeile bei heißt Enddatum, nicht am Anfang der Ansage.
        var endDatePrompts = tts.Calls
            .Where(call => call.Text.Contains("heißt Enddatum.", StringComparison.Ordinal))
            .ToArray();
        Assert.True(
            endDatePrompts.Length >= 2,
            $"Expected the end-date field to be re-prompted after the cross-field violation. Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
    }
}
