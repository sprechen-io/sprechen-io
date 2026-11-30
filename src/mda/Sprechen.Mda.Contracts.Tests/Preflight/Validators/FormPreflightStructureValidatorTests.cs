using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

[CollectionDefinition(Name)]
public sealed class FormPreflightValidatorCollection
{
    public const string Name = "Form preflight validators";
}

[Collection(FormPreflightValidatorCollection.Name)]
public sealed class FormPreflightStructureValidatorTests
{
    [Fact]
    public void FormIdentityValidator_BuildsIndexForValidContract()
    {
        var errors = new List<PreflightIssue>();

        var index = new FormIdentityValidator().Validate(CreateStrictNameContract(), errors);

        Assert.Empty(errors);
        Assert.True(index.VariablesById.ContainsKey("name"));
        Assert.True(index.FieldsById.ContainsKey("nameField"));
        Assert.True(index.FieldGroupsById.ContainsKey("main"));
    }

    [Fact]
    public void FormIdentityValidator_ReturnsDuplicateIdError()
    {
        var contract = CreateStrictNameContract();
        contract.Fields.Add(new FieldDefinition
        {
            FieldId = FieldId.From("nameField"),
            VariableId = VariableId.From("name"),
            Label = new LocalizedText { ["de"] = "Name 2" }
        });
        var errors = new List<PreflightIssue>();

        _ = new FormIdentityValidator().Validate(contract, errors);

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorIdDuplicate && issue.Id == "nameField");
    }

    [Fact]
    public void FormSupportedSubsetValidator_AllowsSupportedSubset()
    {
        var contract = CreateStrictNameContract();
        var errors = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        CreateSupportedSubsetValidator().Validate(contract, index, errors);

        Assert.Empty(errors);
    }

    [Fact]
    public void FormSupportedSubsetValidator_ReturnsUnsupportedInputModeError()
    {
        var contract = CreateStrictNameContract();
        contract.Fields[0].PreferredInputModes = ["telepathy"];
        var errors = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        CreateSupportedSubsetValidator().Validate(contract, index, errors);

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorFeatureNotSupported && issue.Id == "nameField");
    }

    [Fact]
    public void FormReferenceConsistencyValidator_AllowsResolvedReferences()
    {
        var contract = CreateStrictNameContract();
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        CreateReferenceConsistencyValidator().Validate(contract, index, errors, warnings);

        Assert.Empty(errors);
        Assert.Empty(warnings);
    }

    [Fact]
    public void FormReferenceConsistencyValidator_ReturnsMissingVariableReference()
    {
        var contract = CreateStrictNameContract();
        contract.Fields[0].VariableId = VariableId.From("missing");
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        CreateReferenceConsistencyValidator().Validate(contract, index, errors, warnings);

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorRefMissing && issue.Id == "missing");
    }

    [Fact]
    public void FormFieldGroupGraphValidator_AllowsReachableAcyclicGraph()
    {
        var contract = CreateStrictNameContract();
        var errors = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormFieldGroupGraphValidator().Validate(contract.EntryFieldGroupId, index, errors);

        Assert.Empty(errors);
    }

    [Fact]
    public void FormFieldGroupGraphValidator_ReturnsCycleError()
    {
        var contract = CreateStrictNameContract();
        contract.FieldGroups[0].Members.Add(new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("main") });
        var errors = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormFieldGroupGraphValidator().Validate(contract.EntryFieldGroupId, index, errors);

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorFieldGroupCycle && issue.Id == "main");
    }

    private static FormSupportedSubsetValidator CreateSupportedSubsetValidator()
    {
        return new FormSupportedSubsetValidator(new FormConstraintValidator(new FormRuleExpressionValidator()));
    }

    private static FormReferenceConsistencyValidator CreateReferenceConsistencyValidator()
    {
        var ruleExpressionValidator = new FormRuleExpressionValidator();
        return new FormReferenceConsistencyValidator(new FormConstraintValidator(ruleExpressionValidator), ruleExpressionValidator);
    }
}
