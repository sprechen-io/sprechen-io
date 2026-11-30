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
            new()
            {
                VariableId = VariableId.From("ref"),
                Name = "ref",
                ValueType = stringValueType
            },
            new()
            {
                VariableId = VariableId.From("emptyInstruction"),
                Name = "emptyInstruction",
                ValueType = stringValueType
            }
        };
        var fields = new List<FieldDefinition>
        {
            new()
            {
                FieldId = FieldId.From("refField"),
                VariableId = VariableId.From("ref"),
                Label = new LocalizedText { ["de"] = "Referenznummer" },
                Editability = FieldEditability.UserEditable
            },
            new()
            {
                FieldId = FieldId.From("emptyInstructionField"),
                VariableId = VariableId.From("emptyInstruction"),
                Label = new LocalizedText { ["de"] = "Leerhinweis" },
                Editability = FieldEditability.ReadOnly
            }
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
            fields.Add(new FieldDefinition
            {
                FieldId = FieldId.From("instructionField"),
                VariableId = VariableId.From("instruction"),
                Label = new LocalizedText { ["de"] = "Hinweis" },
                Editability = FieldEditability.ReadOnly
            });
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
            fields.Add(new FieldDefinition
            {
                FieldId = FieldId.From("sensitiveField"),
                VariableId = VariableId.From("sensitiveNote"),
                Label = new LocalizedText { ["de"] = "Vertraulich" },
                Editability = FieldEditability.ReadOnly
            });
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
