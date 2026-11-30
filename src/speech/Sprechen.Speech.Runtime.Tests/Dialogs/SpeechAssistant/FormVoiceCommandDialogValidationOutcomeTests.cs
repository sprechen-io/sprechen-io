using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSingleFieldConstraintFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogValidationOutcomeTests
{
    // Ein nicht als Ganzzahl lesbarer Wert muss unrecognized_input auslösen; eine Bereichsverletzung darf dafür nicht gemeldet werden.
    [Fact]
    public async Task ExecuteAsync_WhenUnparseableNumber_RepromptsViaUnrecognizedInput_NotConstraintViolation()
    {
        var contract = CreateGuestCountRangeContract("parserNegativeForm");

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 7);
        speechClient.Queue.EnqueueTranscript("keine Zahl");
        speechClient.Queue.EnqueueTranscript("5");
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
            throw new Xunit.Sdk.XunitException($"Parser-negative dialog timed out. Prompts={prompts}");
        }

        var result = await executionTask;

        Assert.True(result.WasSubmitted);
        Assert.Equal("5", result.ValuesByVariableId["guests"]);

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackRepairAttempt)
                && call.StringArguments.Contains(FormVoiceCommandFieldErrorCodes.UnrecognizedInput));
        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains("form.range.invalid"));
    }

    // Dieselbe Bereichsbedingung weist nicht jede Eingabe zurück.
    [Fact]
    public async Task ExecuteAsync_WhenNumericValueInRange_AcceptsWithoutConstraintViolation()
    {
        var contract = CreateGuestCountRangeContract("rangeControlForm");

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 5);
        speechClient.Queue.EnqueueTranscript("5");
        speechClient.Queue.EnqueueTranscript("übernehmen");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            contract.ApplicationId,
            formId: contract.FormId,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal("5", result.ValuesByVariableId["guests"]);
        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains("form.range.invalid"));
    }

    private static FormContract CreateGuestCountRangeContract(string formId)
        => CreateSingleConstraintIntegerContract(
            formId,
            "guests",
            "Personenzahl",
            new ConstraintDefinition
            {
                ConstraintId = "guestsRange",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("guests") },
                Severity = ConstraintSeverity.Error,
                Code = "form.range.invalid",
                Message = new LocalizedText { ["de"] = "Die Personenzahl muss zwischen 1 und 10 liegen." },
                Kind = ConstraintKind.Range,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    [ConstraintPropertyNames.Min] = JsonDocument.Parse("1").RootElement,
                    [ConstraintPropertyNames.Max] = JsonDocument.Parse("10").RootElement
                }
            });
}
