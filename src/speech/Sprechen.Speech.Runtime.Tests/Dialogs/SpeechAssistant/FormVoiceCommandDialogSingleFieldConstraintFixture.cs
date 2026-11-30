using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogSingleFieldConstraintFixture
{
    internal static async Task<FormVoiceCommandRejectThenAcceptResult> RunSingleFieldRejectThenAcceptAsync(
        FormContract contract,
        string violatingValue,
        string validValue)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateCatalogForContract(contract));
        var mdaFormContracts = new MapMdaFormContractDataClient([contract]);
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            new StructuredCapturingLogger<EvaluationTelemetry>()));

        await EnqueueUtterancesAsync(speechClient, 7);
        speechClient.Queue.EnqueueTranscript(violatingValue);
        speechClient.Queue.EnqueueTranscript(validValue);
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
                $"Reject-then-accept dialog timed out. RecordCallCount={speechClient.RecordCallCount}, Prompts={prompts}");
        }

        var result = await executionTask;
        return new FormVoiceCommandRejectThenAcceptResult(result, telemetry, tts);
    }

    internal static FormContract CreateSingleConstraintStringContract(
        string formId,
        string fieldId,
        string label,
        ConstraintDefinition constraint)
        => CreateSingleConstraintContract(formId, fieldId, label, "string", constraint);

    internal static FormContract CreateSingleConstraintIntegerContract(
        string formId,
        string fieldId,
        string label,
        ConstraintDefinition constraint)
        => CreateSingleConstraintContract(formId, fieldId, label, "integer", constraint);

    internal static FormContract CreateSingleConstraintContract(
        string formId,
        string fieldId,
        string label,
        string valueTypeKind,
        ConstraintDefinition constraint)
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            // Die Anwendungskennung ist hier fest zweisegmentig, weil der Vertrag sie so verlangt und
            // diese Fälle verschiedene Formularregeln innerhalb derselben Anwendung prüfen.
            ApplicationId = "sample.constraint",
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { ["de"] = label },
            DefaultLanguage = "de",
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From(fieldId),
                    Name = fieldId,
                    ValueType = CreateValueType(valueTypeKind)
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From(fieldId),
                    VariableId = VariableId.From(fieldId),
                    Label = new LocalizedText { ["de"] = label },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From(fieldId) }]
                }
            ],
            Constraints = [constraint]
        };
    }
}
