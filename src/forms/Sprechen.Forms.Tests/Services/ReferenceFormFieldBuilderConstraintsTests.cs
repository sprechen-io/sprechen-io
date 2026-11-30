using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;
using static Sprechen.Forms.Tests.Services.ReferenceFormFieldBuilderTestData;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(ReferenceFormFieldBuilderTests))]
public sealed class ReferenceFormFieldBuilderConstraintsTests
{
    [Fact]
    public void BuildFields_WithPatternConstraint_SetsPattern()
    {
        var contract = CreateContractWithConstraint("pattern", "pattern", "\"^[A-Z]+$\"");

        var fields = ProjectFields(contract);

        Assert.Equal("^[A-Z]+$", fields[0].Pattern);
    }

    [Fact]
    public void BuildFields_WithMinLengthConstraint_SetsMinLength()
    {
        var contract = CreateContractWithConstraint("minLength", "minLength", "5");

        var fields = ProjectFields(contract);

        Assert.Equal(5, fields[0].MinLength);
    }

    [Fact]
    public void BuildFields_WithMaxLengthConstraint_SetsMaxLength()
    {
        var contract = CreateContractWithConstraint("maxLength", "maxLength", "100");

        var fields = ProjectFields(contract);

        Assert.Equal(100, fields[0].MaxLength);
    }

    [Fact]
    public void BuildFields_WithNullConstraint_SkipsConstraint()
    {
        var contract = CreateContract();
        contract.Constraints = [null!];

        var fields = ProjectFields(contract);

        Assert.False(fields[0].Required);
    }

    [Fact]
    public void BuildFields_WithNonFieldTargetConstraint_SkipsConstraint()
    {
        var contract = CreateContract();
        contract.Constraints =
        [
            new ConstraintDefinition
            {
                ConstraintId = "c1",
                Target = new ConstraintTargetRef { Kind = "form" },
                Kind = ConstraintKind.Required
            }
        ];

        var fields = ProjectFields(contract);

        Assert.False(fields[0].Required);
    }

    [Fact]
    public void BuildFields_WithEmptyConstraintKind_SkipsConstraint()
    {
        var contract = CreateContract();
        contract.Constraints =
        [
            new ConstraintDefinition
            {
                ConstraintId = "c1",
                Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("email") },
                Kind = ConstraintKind.Unknown
            }
        ];

        var fields = ProjectFields(contract);

        Assert.False(fields[0].Required);
    }

    [Fact]
    public void BuildFields_WithNullAdditionalProperties_ReturnsNullConstraintValues()
    {
        var contract = CreateContractWithConstraint("pattern", null);

        var fields = ProjectFields(contract);

        Assert.Null(fields[0].Pattern);
    }

    [Fact]
    public void BuildFields_WithWrongTypeProperty_ReturnsNull()
    {
        var contract = CreateContractWithConstraint("pattern", "pattern", "123");

        var fields = ProjectFields(contract);

        Assert.Null(fields[0].Pattern);
    }

    [Fact]
    public void BuildFields_WithInvalidNumberForMinLength_ReturnsNull()
    {
        var contract = CreateContractWithConstraint("minLength", "minLength", "\"not-a-number\"");

        var fields = ProjectFields(contract);

        Assert.Null(fields[0].MinLength);
    }
}
