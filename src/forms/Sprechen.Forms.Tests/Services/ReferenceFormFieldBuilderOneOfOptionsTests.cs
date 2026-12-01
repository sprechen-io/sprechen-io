using Xunit;
using static Sprechen.Forms.Tests.Services.ReferenceFormFieldBuilderTestData;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(ReferenceFormFieldBuilderTests))]
public sealed class ReferenceFormFieldBuilderOneOfOptionsTests
{
    [Fact]
    public void BuildFields_WithOneOfConstraint_SetsOneOfValues()
    {
        var contract = CreateContractWithConstraint("oneOf", "values", """["A","B","C"]""");

        var fields = ProjectFields(contract);

        Assert.NotNull(fields[0].Options);
        Assert.Equal(["A", "B", "C"], fields[0].Options!.Select(o => o.Value));
    }

    [Fact]
    public void BuildFields_WithEmptyOneOfArray_ReturnsNull()
    {
        var contract = CreateContractWithConstraint("oneOf", "values", "[]");

        var fields = ProjectFields(contract);

        Assert.Null(fields[0].Options);
    }

    [Fact]
    public void BuildFields_WithNonStringOneOfArrayItems_FiltersItems()
    {
        var contract = CreateContractWithConstraint("oneOf", "values", """["A",123,"B",null]""");

        var fields = ProjectFields(contract);

        Assert.NotNull(fields[0].Options);
        Assert.Equal(["A", "B"], fields[0].Options!.Select(o => o.Value));
    }
}
