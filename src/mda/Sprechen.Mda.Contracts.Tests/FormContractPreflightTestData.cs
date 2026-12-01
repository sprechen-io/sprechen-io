using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;

namespace Sprechen.Mda.Contracts.Tests;

[CollectionDefinition(Name)]
public sealed class FormContractPreflightGraphAndValueCollection
{
    public const string Name = "Form contract graph and value preflight";
}

internal static class FormContractPreflightTestData
{
    private const string StringValueType = """{"kind":"string"}""";

    internal static FormContract CreateNameContract(string valueTypeJson = StringValueType) =>
        CreateSingleFieldContract("name", "Name", valueTypeJson, "nameField", "Name");

    internal static FormContract CreateStrictNameContract(string valueTypeJson = StringValueType)
    {
        var contract = CreateNameContract(valueTypeJson);
        contract.StrictLocalization = true;
        return contract;
    }

    internal static FormContract CreateStrictNameContractWithInputModes(
        List<string> inputModes,
        string valueTypeJson = StringValueType)
    {
        var contract = CreateStrictNameContract(valueTypeJson);
        contract.Fields[0].PreferredInputModes = inputModes;
        return contract;
    }

    internal static FormContract CreateStrictBindingContract(
        string variableId,
        string fieldId,
        string valueTypeJson = StringValueType,
        PrivacyClass privacyClass = PrivacyClass.Personal)
    {
        var contract = CreateSingleFieldContract(variableId, variableId, valueTypeJson, fieldId, fieldId);
        contract.StrictLocalization = true;
        contract.Variables[0].PrivacyClass = privacyClass;
        return contract;
    }

    internal static FormContract CreateStrictNameBindingContract(PrivacyClass privacyClass) =>
        CreateStrictBindingContract("name", "nameField", privacyClass: privacyClass);

    internal static FormContract CreateStrictSecretPinBindingContract(string valueTypeJson = StringValueType) =>
        CreateStrictBindingContract("pin", "pinField", valueTypeJson, PrivacyClass.Secret);

    internal static void SetConfirmationStyle(FieldDefinition field, string confirmationStyle)
    {
        field.Projections = new FieldProjections
        {
            Voice = new FieldVoiceProjection { ConfirmationStyle = confirmationStyle }
        };
    }

    internal static void SetVoiceProfile(FormContract contract, FormVoiceProfile profile)
    {
        contract.Projections = new ContractProjections
        {
            Voice = new VoiceProjection { FormVoiceProfile = profile }
        };
    }

    internal static void AssertPrivacyGuardrailViolation(PreflightResult result, string id, string path)
    {
        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorPrivacyGuardrailViolation
            && issue.Id == id
            && issue.Path == path);
    }

    internal static FormContract CreateValueTypeContract(string valueTypeJson) =>
        CreateSingleFieldContract("v1", "Var1", valueTypeJson, "f1", "Feld");

    internal static FormContract CreateRuleContract(string scope, JsonElement whenExpression, JsonElement action)
    {
        var contract = CreateNameContract();
        var rule = CreateRule("rule1", scope, whenExpression);
        rule.Then = [action];
        contract.Rules = [rule];
        return contract;
    }

    internal static JsonElement CreateCopyValueActionWithMissingVariables() =>
        ParseJsonElement("""{"kind":"copyValue","fromVariableId":"unknownFrom","toVariableId":"unknownTo"}""");

    internal static RuleDefinition CreateRule(string ruleId, string scope, JsonElement whenExpression) => new()
    {
        RuleId = ruleId,
        Scope = scope,
        When = whenExpression
    };

    internal static ConstraintDefinition CreateNamePatternConstraint(string pattern, string message) => new()
    {
        ConstraintId = "constraint.pattern",
        Kind = ConstraintKind.Pattern,
        Scope = ConstraintScope.Field,
        Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("nameField") },
        Message = new LocalizedText { ["de"] = message },
        AdditionalProperties = new Dictionary<string, JsonElement>
        {
            ["pattern"] = JsonSerializer.SerializeToElement(pattern)
        }
    };

    internal static ConstraintDefinition DeserializeConstraint(string json)
    {
        ConstraintDefinition? constraint = null;
        var exception = Record.Exception(() =>
            constraint = JsonSerializer.Deserialize<ConstraintDefinition>(json));

        Assert.Null(exception);
        Assert.NotNull(constraint);
        return constraint;
    }

    internal static FormContract CreateSingleFieldContract(
        string variableId,
        string variableName,
        string valueTypeJson,
        string fieldId,
        string fieldLabel)
    {
        var entryGroupId = FieldGroupId.From("main");

        var contract = new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test-app",
            FormId = FormId.From("test-form"),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = entryGroupId,
            StrictLocalization = false,
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = entryGroupId,
                    Title = new LocalizedText { ["de"] = "Main" }
                }
            ]
        };
        AddBoundField(contract, fieldId, fieldLabel, CreateVariable(variableId, variableName, valueTypeJson));
        return contract;
    }

    internal static VariableDefinition CreateVariable(
        string variableId,
        string variableName,
        string valueTypeJson = StringValueType) => new()
    {
        VariableId = VariableId.From(variableId),
        Name = variableName,
        ValueType = ParseJsonElement(valueTypeJson)
    };

    internal static FieldDefinition AddBoundField(
        FormContract contract,
        string fieldId,
        string fieldLabel,
        VariableDefinition variable)
    {
        var field = new FieldDefinition
        {
            FieldId = FieldId.From(fieldId),
            VariableId = variable.VariableId,
            Label = new LocalizedText { ["de"] = fieldLabel },
            Editability = FieldEditability.UserEditable
        };
        contract.Variables.Add(variable);
        contract.Fields.Add(field);
        contract.FieldGroups[0].Members.Add(new FieldGroupMember { Kind = "field", FieldId = field.FieldId });
        return field;
    }

    internal static JsonElement ParseJsonElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
