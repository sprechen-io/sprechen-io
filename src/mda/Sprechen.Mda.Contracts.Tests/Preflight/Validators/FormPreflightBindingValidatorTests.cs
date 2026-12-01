using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

[Collection(FormPreflightValidatorCollection.Name)]
public sealed class FormPreflightBindingValidatorTests
{
    [Fact]
    public void FormBindingValueTypeValidator_AllowsStringCodeStyleBinding()
    {
        var errors = ValidateCodeStyleBinding(CreateStrictNameContract());

        Assert.Empty(errors);
    }

    [Fact]
    public void FormBindingValueTypeValidator_ReturnsCodeStyleMismatch()
    {
        var errors = ValidateCodeStyleBinding(CreateStrictNameContract("""{"kind":"integer"}"""));

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorBindingTypeMismatch && issue.Id == "nameField");
    }

    private static List<PreflightIssue> ValidateCodeStyleBinding(FormContract contract)
    {
        contract.Fields[0].CodeStyle = true;
        var errors = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);
        new FormBindingValueTypeValidator().Validate(contract, index, errors);
        return errors;
    }
}
