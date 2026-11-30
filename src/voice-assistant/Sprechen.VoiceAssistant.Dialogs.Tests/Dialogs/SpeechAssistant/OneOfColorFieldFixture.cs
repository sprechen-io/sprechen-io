using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class OneOfColorFieldFixture
{
    internal static FormContract CreateOneOfContract()
    {
        var stringValueType = JsonDocument.Parse("{\"kind\":\"string\"}").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
            DefaultLanguage = "de",
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("color"),
                    Name = "color",
                    ValueType = stringValueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("colorField"),
                    VariableId = VariableId.From("color"),
                    Label = new LocalizedText { ["de"] = "Farbe" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("colorField") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "colorOneOf",
                    Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("colorField") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.oneOf.invalid",
                    Message = new LocalizedText { ["de"] = "Diese Farbe ist nicht zulässig." },
                    Remediation = new LocalizedText { ["de"] = "Bitte Rot, Grün oder Blau nennen." },
                    Kind = ConstraintKind.OneOf,
                    AdditionalProperties = new Dictionary<string, JsonElement>
                    {
                        ["values"] = JsonDocument.Parse("[\"Rot\",\"Gr\\u00fcn\",\"Blau\"]").RootElement
                    }
                }
            ]
        };
    }

    internal static FormFieldSnapshot CreateColorFieldSnapshot()
    {
        return new FormFieldSnapshot(
            Identity: new FormFieldIdentitySnapshot(
                FieldId: "colorField",
                VariableId: "color",
                FieldGroupId: "main"),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: "Main",
                Label: "Farbe",
                HelpText: null,
                Examples: [],
                Options: []),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));
    }
}
