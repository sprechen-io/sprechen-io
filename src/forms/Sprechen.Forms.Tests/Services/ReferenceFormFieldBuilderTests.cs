using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;
using static Sprechen.Forms.Tests.Services.ReferenceFormFieldBuilderTestData;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(ReferenceFormFieldBuilderTests))]
public sealed class ReferenceFormFieldBuilderTests
{
    private readonly FormSurfaceDefinitionBuilder _builder = new();

    [Fact]
    public void BuildFields_WithNullContract_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _builder.BuildFormSurfaceDefinition(null!, "de", PolitenessLevel.Formal));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void BuildFields_WithEmptyOrWhitespaceLanguage_ThrowsArgumentException(string language)
    {
        var contract = CreateContract();

        Assert.Throws<ArgumentException>(() => _builder.BuildFormSurfaceDefinition(contract, language, PolitenessLevel.Formal));
    }

    [Fact]
    public void BuildFields_WithNullLanguage_ThrowsArgumentNullException()
    {
        var contract = CreateContract();

        Assert.Throws<ArgumentNullException>(() => _builder.BuildFormSurfaceDefinition(contract, null!, PolitenessLevel.Formal));
    }

    [Fact]
    public void BuildFields_WithEmptyFields_ReturnsEmptyList()
    {
        var contract = CreateContract();
        contract.Fields = [];

        var fields = ProjectFields(contract);

        Assert.Empty(fields);
    }

    [Fact]
    public void BuildFields_WithEmptyFieldGroups_ReturnsEmptyList()
    {
        var contract = CreateContract();
        contract.FieldGroups = [];

        var fields = ProjectFields(contract);

        Assert.Empty(fields);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BuildFields_WithNullOrEmptyEntryFieldGroupId_ReturnsEmptyList(string? entryFieldGroupId)
    {
        var contract = CreateContract();
        contract.EntryFieldGroupId = string.IsNullOrWhiteSpace(entryFieldGroupId) ? default : FieldGroupId.From(entryFieldGroupId);

        var fields = ProjectFields(contract);

        Assert.Empty(fields);
    }
}
