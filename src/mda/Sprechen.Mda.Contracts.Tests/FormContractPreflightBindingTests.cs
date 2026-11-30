using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightBindingAndPrivacyCollection.Name)]
public sealed class FormContractPreflightBindingTests
{
    [Fact]
    public void Validate_WhenDateFormatHintUsesStringValueType_AllowsPresentationOnlyHint()
    {
        var contract = CreateStrictBindingContract(
            variableId: "birthDate",
            fieldId: "birthDateField",
            valueTypeJson: """{"kind":"string","formatHint":"date"}""");

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }
}
