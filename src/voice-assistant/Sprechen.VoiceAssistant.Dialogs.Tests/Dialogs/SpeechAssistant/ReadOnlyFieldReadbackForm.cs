using System.Text.Json;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class ReadOnlyFieldReadbackForm
{
    internal const string InstructionText = "Die Referenznummer steht oben rechts auf der Rechnung.";
    internal const string SensitiveText = "Interner Vorgang 12345678";

    internal static FormContract CreateContract(bool includeSensitiveField, bool includeValuedField)
    {
        var stringValueType = JsonDocument.Parse("""{"kind":"string"}""").RootElement;

        var variables = new List<VariableDefinition>
        {
            GermanFormTestBuilder.CreateVariable(VariableId.From("ref"), "ref", stringValueType),
            GermanFormTestBuilder.CreateVariable(
                VariableId.From("emptyInstruction"), "emptyInstruction", stringValueType)
        };
        var fields = new List<FieldDefinition>
        {
            GermanFormTestBuilder.CreateField("refField", "ref", "Referenznummer", FieldEditability.UserEditable),
            GermanFormTestBuilder.CreateField(
                "emptyInstructionField", "emptyInstruction", "Leerhinweis", FieldEditability.ReadOnly)
        };
        var members = new List<FieldGroupMember>
        {
            new() { Kind = "field", FieldId = FieldId.From("refField") },
            new() { Kind = "field", FieldId = FieldId.From("emptyInstructionField") }
        };

        if (includeValuedField)
        {
            variables.Add(new VariableDefinition
            {
                VariableId = VariableId.From("instruction"),
                Name = "instruction",
                ValueType = stringValueType,
                InitialValue = JsonDocument.Parse($"\"{InstructionText}\"").RootElement
            });
            fields.Add(GermanFormTestBuilder.CreateField(
                "instructionField", "instruction", "Hinweis", FieldEditability.ReadOnly));
            members.Add(new FieldGroupMember { Kind = "field", FieldId = FieldId.From("instructionField") });
        }

        if (includeSensitiveField)
        {
            variables.Add(new VariableDefinition
            {
                VariableId = VariableId.From("sensitiveNote"),
                Name = "sensitiveNote",
                ValueType = stringValueType,
                PrivacyClass = PrivacyClass.Sensitive,
                InitialValue = JsonDocument.Parse($"\"{SensitiveText}\"").RootElement
            });
            fields.Add(GermanFormTestBuilder.CreateField(
                "sensitiveField", "sensitiveNote", "Vertraulich", FieldEditability.ReadOnly));
            members.Add(new FieldGroupMember { Kind = "field", FieldId = FieldId.From("sensitiveField") });
        }

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables = variables,
            Fields = fields,
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Hauptteil" },
                    Members = members
                }
            ]
        };
    }
}
