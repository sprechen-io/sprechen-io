using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightGraphAndValueCollection.Name)]
public sealed class FormContractPreflightVariableValueTests
{
    [Fact]
    public void Validate_WhenVariableInitialValueIsNull_ReturnsNullForbiddenError()
    {
        var contract = CreateSingleFieldContract("age", "Age", """{"kind":"integer"}""", "ageField", "Alter");
        contract.StrictLocalization = true;
        contract.Variables[0].InitialValue = ParseJsonElement("null");

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorNullForbidden
            && e.Id == "age");
    }

    [Fact]
    public void Validate_WhenStringTypeMinLengthExceedsMaxLength_EmitsSettingsInvalid()
    {
        var contract = CreateValueTypeContract(
            """{"kind":"string","minLength":10,"maxLength":5}""");

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorSettingsInvalid
            && e.Path == "$.variables[0].valueType");
    }

    [Fact]
    public void Validate_WhenSetTypeMinSelectedExceedsMaxSelected_EmitsSettingsInvalid()
    {
        var contract = CreateValueTypeContract(
            """{"kind":"set","values":[{"value":"a","label":{"de":"A"}},{"value":"b","label":{"de":"B"}}],"minSelected":3,"maxSelected":1}""");

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorSettingsInvalid
            && e.Path == "$.variables[0].valueType");
    }

    [Fact]
    public void Validate_WhenDecimalTypeScaleExceedsPrecision_EmitsSettingsInvalid()
    {
        var contract = CreateValueTypeContract(
            """{"kind":"decimal","precision":5,"scale":8}""");

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorSettingsInvalid
            && e.Path == "$.variables[0].valueType");
    }

    [Theory]
    [InlineData("""{"kind":"decimal","precision":5,"scale":2}""")]
    [InlineData("""{"kind":"dateTime"}""")]
    [InlineData("""{"kind":"object","properties":{}}""")]
    [InlineData("""{"kind":"list","itemType":{"kind":"string"}}""")]
    [InlineData("""{"kind":"custom","typeName":"domain-type"}""")]
    public void Validate_WhenValueTypeUsesPf09Extension_EmitsFeatureNotSupported(string valueTypeJson)
    {
        var contract = CreateValueTypeContract(valueTypeJson);

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorFeatureNotSupported
            && e.Path == "$.variables[0].valueType");
    }

    [Fact]
    public void Validate_WhenValueTypeRangesValid_NoSettingsError()
    {
        var contract = CreateValueTypeContract(
            """{"kind":"string","minLength":1,"maxLength":100}""");

        var result = FormContractPreflight.Validate(contract);

        Assert.DoesNotContain(result.Errors, e =>
            e.Code == PreflightCodes.ErrorSettingsInvalid
            && e.Path == "$.variables[0].valueType");
    }
}
