using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

[Collection(FormPreflightValidatorCollection.Name)]
public sealed class FormPreflightPrivacyValidatorTests
{
    [Fact]
    public void FormPrivacyValidator_AllowsPublicVariable()
    {
        var contract = CreateStrictNameContract();
        var errors = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormPrivacyValidator().Validate(contract, index, errors);

        Assert.Empty(errors);
    }

    [Fact]
    public void FormPrivacyValidator_ReturnsSecretVoiceInputViolation()
    {
        var contract = CreateStrictNameContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Secret;
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy { VoiceInputPolicy = "recommended" };
        var errors = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormPrivacyValidator().Validate(contract, index, errors);

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorPrivacyGuardrailViolation && issue.Id == "name");
    }
}
