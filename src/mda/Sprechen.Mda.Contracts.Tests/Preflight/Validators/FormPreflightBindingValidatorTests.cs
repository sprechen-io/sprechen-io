using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

[Collection(FormPreflightValidatorCollection.Name)]
public sealed class FormPreflightBindingValidatorTests
{
    [Fact]
    public void FormBindingValueTypeValidator_AllowsStringCodeStyleBinding()
    {
        var contract = CreateStrictNameContract();
        contract.Fields[0].CodeStyle = true;
        var errors = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormBindingValueTypeValidator().Validate(contract, index, errors);

        Assert.Empty(errors);
    }

    [Fact]
    public void FormBindingValueTypeValidator_ReturnsCodeStyleMismatch()
    {
        var contract = CreateStrictNameContract();
        contract.Variables[0].ValueType = ParseJsonElement("""{"kind":"integer"}""");
        contract.Fields[0].CodeStyle = true;
        var errors = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormBindingValueTypeValidator().Validate(contract, index, errors);

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorBindingTypeMismatch && issue.Id == "nameField");
    }
}
