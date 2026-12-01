using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Speech.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogDateOrderContract
{
    internal static FormContract Create()
    {
        var dateValueType = CreateValueType("date");
        var comparison = JsonDocument.Parse(
            "{\"leftVariableId\":\"endDate\",\"rightVariableId\":\"startDate\",\"operator\":\"gte\"}").RootElement;

        var dateOrder = CreateGermanFieldErrorConstraint(
            "endAfterStart",
            FieldId.From("endDateField"),
            ConstraintKind.CompareVariables,
            "form.dateOrder",
            "Das Enddatum muss nach dem Startdatum liegen.",
            (ConstraintPropertyNames.LeftVariableId, comparison.GetProperty(ConstraintPropertyNames.LeftVariableId)),
            (ConstraintPropertyNames.RightVariableId, comparison.GetProperty(ConstraintPropertyNames.RightVariableId)),
            (ConstraintPropertyNames.Operator, comparison.GetProperty(ConstraintPropertyNames.Operator)));
        dateOrder.Remediation = new LocalizedText { ["de"] = "Bitte ein Enddatum am oder nach dem Startdatum angeben." };

        var contract = CreateGermanContract("sample.date-order", "dateOrderForm", "Zeitraum", "main");
        contract.DefaultLanguage = "de";
        contract.Variables =
        [
            GermanFormTestBuilder.CreateVariable(VariableId.From("startDate"), "startDate", dateValueType),
            GermanFormTestBuilder.CreateVariable(VariableId.From("endDate"), "endDate", dateValueType)
        ];
        contract.Fields =
        [
            GermanFormTestBuilder.CreateField("startDateField", "startDate", "Startdatum", FieldEditability.UserEditable),
            GermanFormTestBuilder.CreateField("endDateField", "endDate", "Enddatum", FieldEditability.UserEditable)
        ];
        contract.FieldGroups = [GermanFormTestBuilder.CreateGroup("main", "Zeitraum", "startDateField", "endDateField")];
        contract.Constraints = [dateOrder];
        return contract;
    }
}
