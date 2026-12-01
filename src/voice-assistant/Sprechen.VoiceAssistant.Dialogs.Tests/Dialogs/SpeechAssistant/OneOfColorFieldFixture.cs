using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class OneOfColorFieldFixture
{
    internal static FormContract CreateOneOfContract()
    {
        var stringValueType = JsonDocument.Parse("{\"kind\":\"string\"}").RootElement;

        var contract = GermanMainFormTestContract.CreateSingleField(
            applicationId: "app",
            formId: FormId.From("current"),
            variable: GermanFormTestBuilder.CreateVariable(VariableId.From("color"), "color", stringValueType),
            field: GermanFormTestBuilder.CreateField("colorField", "color", "Farbe", FieldEditability.UserEditable),
            entryGroup: GermanFormTestBuilder.CreateGroup("main", "Main", "colorField"),
            displayName: new LocalizedText { ["de"] = "Teil 1" },
            defaultLanguage: "de");
        contract.Constraints =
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
        ];
        return contract;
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
