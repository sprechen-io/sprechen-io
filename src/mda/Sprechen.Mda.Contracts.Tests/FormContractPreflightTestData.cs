using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Mda.Contracts.Tests;

[CollectionDefinition(Name)]
public sealed class FormContractPreflightGraphAndValueCollection
{
    public const string Name = "Form contract graph and value preflight";
}

internal static class FormContractPreflightTestData
{
    internal static FormContract CreateNameContract() =>
        CreateSingleFieldContract("name", "Name", """{"kind":"string"}""", "nameField", "Name");

    internal static FormContract CreateStrictNameContract()
    {
        var contract = CreateNameContract();
        contract.StrictLocalization = true;
        return contract;
    }

    internal static FormContract CreateStrictBindingContract(string variableId, string fieldId, string valueTypeJson)
    {
        var contract = CreateSingleFieldContract(variableId, variableId, valueTypeJson, fieldId, fieldId);
        contract.StrictLocalization = true;
        contract.Variables[0].PrivacyClass = PrivacyClass.Personal;
        return contract;
    }

    internal static void SetConfirmationStyle(FieldDefinition field, string confirmationStyle)
    {
        field.Projections = new FieldProjections
        {
            Voice = new FieldVoiceProjection { ConfirmationStyle = confirmationStyle }
        };
    }

    internal static FormContract CreateValueTypeContract(string valueTypeJson) =>
        CreateSingleFieldContract("v1", "Var1", valueTypeJson, "f1", "Feld");

    internal static FormContract CreateRuleContract(string scope, JsonElement whenExpression, JsonElement action)
    {
        var contract = CreateNameContract();
        contract.Rules =
        [
            new RuleDefinition
            {
                RuleId = "rule1",
                Scope = scope,
                When = whenExpression,
                Then = [action]
            }
        ];
        return contract;
    }

    internal static FormContract CreateSingleFieldContract(
        string variableId,
        string variableName,
        string valueTypeJson,
        string fieldId,
        string fieldLabel)
    {
        var boundVariableId = VariableId.From(variableId);
        var memberFieldId = FieldId.From(fieldId);
        var entryGroupId = FieldGroupId.From("main");

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test-app",
            FormId = FormId.From("test-form"),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = entryGroupId,
            StrictLocalization = false,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = boundVariableId,
                    Name = variableName,
                    ValueType = ParseJsonElement(valueTypeJson)
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = memberFieldId,
                    VariableId = boundVariableId,
                    Label = new LocalizedText { ["de"] = fieldLabel },
                    Editability = FieldEditability.UserEditable,
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = entryGroupId,
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = memberFieldId }]
                }
            ]
        };
    }

    internal static JsonElement ParseJsonElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
