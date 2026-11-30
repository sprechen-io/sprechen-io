using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Localization;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class FormRuleLoopGuardTestContracts
{
    internal static FormContract CreateNonConvergingRulesContract()
        => CreateContractWithRules(
        [
            new RuleDefinition
            {
                RuleId = "r-oscillate",
                Priority = 0,
                Scope = RuleScopes.OnInit,
                When = ParseJson("""{"kind":"equals","left":{"kind":"var","variableId":"flag"},"right":{"kind":"const","value":true}}"""),
                Then = [ParseJson("""{"kind":"setValue","variableId":"flag","value":false}""")],
                Else = [ParseJson("""{"kind":"setValue","variableId":"flag","value":true}""")]
            }
        ]);

    internal static FormContract CreateConvergingRulesContract()
        => CreateContractWithRules(
        [
            new RuleDefinition
            {
                RuleId = "r-converge",
                Priority = 0,
                Scope = RuleScopes.OnInit,
                When = ParseJson("""{"kind":"equals","left":{"kind":"const","value":1},"right":{"kind":"const","value":1}}"""),
                Then = [ParseJson("""{"kind":"setValue","variableId":"flag","value":false}""")]
            }
        ]);

    private static FormContract CreateContractWithRules(List<RuleDefinition> rules)
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("flag"),
                    Name = "flag",
                    ValueType = JsonDocument.Parse("""{"kind":"boolean"}""").RootElement
                },
                new VariableDefinition
                {
                    VariableId = VariableId.From("name"),
                    Name = "name",
                    ValueType = JsonDocument.Parse("""{"kind":"string"}""").RootElement
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }
                    ]
                }
            ],
            Rules = rules
        };
    }

    private static JsonElement ParseJson(string json)
        => JsonDocument.Parse(json).RootElement;
}
