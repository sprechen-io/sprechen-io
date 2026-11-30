using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandSingleFieldContracts
{
    internal static FormContract CreateOneFieldContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "one-field",
            FormId = FormId.From("one-field"),
            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                CreateStringVariable("name")
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ]
        };
    }

    internal static FormContract CreateRequiredOneFieldContract()
    {
        var valueType = CreateValueType("string");

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "one-field",
            FormId = FormId.From("one-field"),
            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("name"),
                    Name = "name",
                    ValueType = valueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "name_required",
                    Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("name") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.required",
                    Message = new LocalizedText { ["de"] = "Name ist erforderlich." },
                    Kind = ConstraintKind.Required
                }
            ]
        };
    }

    internal static FormContract CreateInputModeContract(params string[] preferredInputModes)
        => CreateInputModeContractCore(formatHint: null, preferredInputModes);

    internal static FormContract CreateDigitFriendlyInputModeContract(params string[] preferredInputModes)
        => CreateInputModeContractCore(formatHint: "phone", preferredInputModes);

    private static FormContract CreateInputModeContractCore(string? formatHint, params string[] preferredInputModes)
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "one-field",
            FormId = FormId.From("one-field"),
            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables = [CreateStringVariable("name", formatHint)],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" },
                    PreferredInputModes = preferredInputModes.ToList(),
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ]
        };
    }
}
