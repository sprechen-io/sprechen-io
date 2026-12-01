using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Speech.TestDoubles;

public static class GermanFormTestBuilder
{
    public static FormContract CreatePromptContract(params (string PromptId, string Text)[] prompts)
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            Projections = new ContractProjections
            {
                Voice = new VoiceProjection
                {
                    Hints = new VoiceHintsDefinition
                    {
                        Prompts = prompts.Select(prompt => new VoicePrompt
                        {
                            PromptId = prompt.PromptId,
                            Text = new LocalizedText { ["de"] = prompt.Text }
                        }).ToList()
                    }
                }
            }
        };

    public static VariableDefinition CreateVariable(VariableId variableId, string name, JsonElement valueType)
        => new()
        {
            VariableId = variableId,
            Name = name,
            ValueType = valueType
        };

    public static FieldDefinition CreateField(
        string fieldId,
        string variableId,
        string label,
        FieldEditability editability = FieldEditability.Unknown)
        => new()
        {
            FieldId = FieldId.From(fieldId),
            VariableId = VariableId.From(variableId),
            Label = new LocalizedText { ["de"] = label },
            Editability = editability
        };

    public static FieldGroupDefinition CreateGroup(string groupId, string title, params string[] fieldIds)
        => new()
        {
            FieldGroupId = FieldGroupId.From(groupId),
            Title = new LocalizedText { ["de"] = title },
            Members = fieldIds.Select(CreateFieldMember).ToList()
        };

    public static FieldGroupMember CreateFieldMember(string fieldId)
        => new() { Kind = MemberKinds.Field, FieldId = FieldId.From(fieldId) };
}
