using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

public sealed class FormContractPreflightRuleOwnerTests
{
    [Fact]
    public void Validate_WhenVoicePromptsDuplicateIds_ReturnsDuplicatePromptId()
    {
        var contract = CreateStrictNameContract();
        contract.Projections = new ContractProjections
        {
            Voice = new VoiceProjection
            {
                Hints = new VoiceHintsDefinition
                {
                    Prompts =
                    [
                        new VoicePrompt
                        {
                            PromptId = "prompt.main",
                            Text = new LocalizedText { ["de"] = "Hallo" }
                        },
                        new VoicePrompt
                        {
                            PromptId = "prompt.main",
                            Text = new LocalizedText { ["de"] = "Noch einmal" }
                        }
                    ]
                }
            }
        };

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorIdDuplicate
            && issue.Path == "$.projections.voice.hints.prompts[1].promptId"
            && issue.Id == "prompt.main");
    }

    [Fact]
    public void Validate_WhenFieldGroupMemberKindUnsupported_ReturnsFeatureNotSupported()
    {
        var contract = CreateStrictNameContract();
        contract.FieldGroups[0].Members.Add(new FieldGroupMember { Kind = "section", FieldId = FieldId.From("nameField") });

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Path == "$.fieldGroups[0].members[1].kind"
            && issue.Id == "main");
    }

    [Fact]
    public void Validate_WhenCopyValueActionReferencesUnknownVariables_ReturnsBothMissingRefs()
    {
        var contract = CreateStrictNameContractWithRule(
            "copy-rule",
            "onInit",
            ParseJsonElement("""{"kind":"isSet","variableId":"name"}"""));
        contract.Rules[0].Then = [CreateCopyValueActionWithMissingVariables()];

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorRefMissing
            && issue.Path == "$.rules[0].then[0].fromVariableId"
            && issue.Id == "unknownFrom");
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorRefMissing
            && issue.Path == "$.rules[0].then[0].toVariableId"
            && issue.Id == "unknownTo");
    }

    [Fact]
    public void Validate_WhenVariableInitialValueIsNull_ReturnsNullForbidden()
    {
        var contract = CreateStrictNameContract();
        contract.Variables[0].InitialValue = ParseJsonElement("null");

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorNullForbidden
            && issue.Path == "$.variables[0].initialValue"
            && issue.Id == "name");
    }

    [Fact]
    public void Validate_WhenRuleScopeUnsupported_ReturnsFeatureNotSupported()
    {
        var contract = CreateStrictNameContractWithRule(
            "scope-rule",
            "perRender",
            ParseJsonElement("""{"kind":"isSet","variableId":"name"}"""));

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Path == "$.rules[0].scope"
            && issue.Id == "scope-rule");
    }

    [Fact]
    public void Validate_WhenConstValueExpressionIsNull_ReturnsNullForbidden()
    {
        var contract = CreateStrictNameContractWithRule(
            "const-rule",
            "onInit",
            ParseJsonElement(
                """{"kind":"equals","left":{"kind":"const","value":null},"right":{"kind":"const","value":"x"}}"""));

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorNullForbidden
            && issue.Path == "$.rules[0].when.left.value");
    }

    [Fact]
    public void Validate_WhenValueExpressionReferencesUnknownVariable_ReturnsWarning()
    {
        var contract = CreateStrictNameContractWithRule(
            "value-ref-rule",
            "onInit",
            ParseJsonElement(
                """{"kind":"equals","left":{"kind":"var","variableId":"unknown"},"right":{"kind":"const","value":"x"}}"""));

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, issue =>
            issue.Code == PreflightCodes.WarnExprVarUnknown
            && issue.Path == "$.rules[0].when.left.variableId"
            && issue.Id == "unknown");
    }

    private static FormContract CreateStrictNameContractWithRule(string ruleId, string scope, JsonElement whenExpression)
    {
        var contract = CreateStrictNameContract();
        contract.Rules = [CreateRule(ruleId, scope, whenExpression)];
        return contract;
    }
}
