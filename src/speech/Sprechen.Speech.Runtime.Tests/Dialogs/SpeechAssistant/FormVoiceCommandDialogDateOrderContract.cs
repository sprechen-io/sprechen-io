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

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "sample.date-order",
            FormId = FormId.From("dateOrderForm"),
            DisplayName = new LocalizedText { ["de"] = "Zeitraum" },
            DefaultLanguage = "de",
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition { VariableId = VariableId.From("startDate"), Name = "startDate", ValueType = dateValueType },
                new VariableDefinition { VariableId = VariableId.From("endDate"), Name = "endDate", ValueType = dateValueType }
            ],
            Fields =
            [
                GermanFormTestBuilder.CreateField(
                    "startDateField", "startDate", "Startdatum", FieldEditability.UserEditable),
                GermanFormTestBuilder.CreateField("endDateField", "endDate", "Enddatum", FieldEditability.UserEditable)
            ],
            FieldGroups = [GermanFormTestBuilder.CreateGroup("main", "Zeitraum", "startDateField", "endDateField")],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "endAfterStart",
                    Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("endDateField") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.dateOrder",
                    Message = new LocalizedText { ["de"] = "Das Enddatum muss nach dem Startdatum liegen." },
                    Remediation = new LocalizedText { ["de"] = "Bitte ein Enddatum am oder nach dem Startdatum angeben." },
                    Kind = ConstraintKind.CompareVariables,
                    AdditionalProperties = new Dictionary<string, JsonElement>
                    {
                        ["leftVariableId"] = comparison.GetProperty("leftVariableId"),
                        ["rightVariableId"] = comparison.GetProperty("rightVariableId"),
                        ["operator"] = comparison.GetProperty("operator")
                    }
                }
            ]
        };
    }
}
