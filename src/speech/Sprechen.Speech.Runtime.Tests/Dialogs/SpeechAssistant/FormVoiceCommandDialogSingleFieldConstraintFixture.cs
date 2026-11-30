using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Speech.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogExecutionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogSingleFieldConstraintFixture
{
    internal static async Task<FormVoiceCommandRejectThenAcceptResult> RunSingleFieldRejectThenAcceptAsync(
        FormContract contract,
        string violatingValue,
        string validValue)
    {
        var (dialog, speechClient, tts, telemetry, _) = await ArrangeContractDialogAsync(
            contract, 7, violatingValue, validValue, "übernehmen", "absenden");

        var result = await RunDialogWithTimeoutAsync(
            dialog,
            contract,
            tts,
            prompts => $"Reject-then-accept dialog timed out. RecordCallCount={speechClient.RecordCallCount}, Prompts={prompts}");
        return new FormVoiceCommandRejectThenAcceptResult(result, telemetry, tts);
    }

    internal static FormContract CreateGuestCountRangeContract(string formId)
        => CreateSingleConstraintIntegerContract(
            formId,
            "guests",
            "Personenzahl",
            CreateGermanFieldErrorConstraint(
                "guestsRange",
                FieldId.From("guests"),
                ConstraintKind.Range,
                "form.range.invalid",
                "Die Personenzahl muss zwischen 1 und 10 liegen.",
                new Dictionary<string, JsonElement>
                {
                    [ConstraintPropertyNames.Min] = JsonDocument.Parse("1").RootElement,
                    [ConstraintPropertyNames.Max] = JsonDocument.Parse("10").RootElement
                }));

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
        // Die Anwendungskennung ist zweisegmentig, weil der Vertrag sie so verlangt und
        // diese Fälle verschiedene Formularregeln innerhalb derselben Anwendung prüfen.
        => CreateSingleConstraintContract("sample.constraint", formId, fieldId, label, CreateValueType(valueTypeKind), constraint);

    internal static FormContract CreateSingleConstraintContract(
        string applicationId,
        string formId,
        string fieldId,
        string label,
        JsonElement valueType,
        ConstraintDefinition constraint)
    {
        var contract = CreateGermanSingleFieldContract(
            applicationId, formId, label, GermanFormTestBuilder.CreateField(fieldId, fieldId, label, FieldEditability.UserEditable));
        contract.DefaultLanguage = "de";
        contract.Variables = [GermanFormTestBuilder.CreateVariable(VariableId.From(fieldId), fieldId, valueType)];
        contract.Constraints = [constraint];
        return contract;
    }
}
