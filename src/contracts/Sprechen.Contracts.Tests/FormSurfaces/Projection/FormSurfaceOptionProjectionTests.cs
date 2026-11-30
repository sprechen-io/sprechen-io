using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Contracts.Tests.FormSurfaces.Projection;

public sealed class FormSurfaceOptionProjectionTests
{
    private readonly FormSurfaceProjectionTestContractFactory _factory = new();

    [Fact]
    public void FormOptionProjector_ProjectOptions_ResolvesEnumAndBooleanOptions()
    {
        var contract = _factory.CreateContractShell();
        var enumVariable = _factory.CreateVariable(
            "colorVar",
            """
            {"kind":"enum","values":[{"code":"red","displayName":{"de":"Rot"}},{"code":"blue","displayName":{"de":"Blau"}}]}
            """);
        var projector = new FormOptionProjector();

        var enumOptions = projector.ProjectOptions(
            contract,
            ValueTypeKinds.Enum,
            enumVariable,
            FieldConstraints.Empty,
            "de",
            PolitenessLevel.Formal);
        var booleanOptions = projector.ProjectOptions(
            contract,
            ValueTypeKinds.Boolean,
            null,
            FieldConstraints.Empty,
            "es",
            PolitenessLevel.Formal);

        Assert.Collection(
            enumOptions!,
            red => Assert.Equal(("red", "Rot"), (red.Value, red.Label)),
            blue => Assert.Equal(("blue", "Blau"), (blue.Value, blue.Label)));
        Assert.Collection(
            booleanOptions!,
            yes => Assert.Equal(("true", "S\u00ed"), (yes.Value, yes.Label)),
            no => Assert.Equal(("false", "No"), (no.Value, no.Label)));
    }

    [Fact]
    public void FormEnumLikeOptionProjector_TryProject_SkipsMalformedOptions()
    {
        var contract = _factory.CreateContractShell();
        var valueType = _factory.ParseJsonElement(
            """
            {"kind":"enum","values":[{"code":"valid","displayName":{"de":"G\u00fcltig"}},{"displayName":{"de":"Invalid"}},{"code":""}]}
            """);

        var projected = new FormEnumLikeOptionProjector().TryProject(
            contract,
            valueType,
            "de",
            PolitenessLevel.Formal,
            out var options);

        Assert.True(projected);
        var option = Assert.Single(options);
        Assert.Equal(("valid", "G\u00fcltig"), (option.Value, option.Label));
    }

    [Fact]
    public void FormSurfaceOptionLabelResolver_Resolve_WithMissingDisplayName_ReturnsFallback()
    {
        var contract = _factory.CreateContractShell();
        var optionElement = _factory.ParseJsonElement("""{"code":"fallback"}""");

        var label = new FormSurfaceOptionLabelResolver().Resolve(
            contract,
            optionElement,
            "fallback",
            "de",
            PolitenessLevel.Formal);

        Assert.Equal("fallback", label);
    }

    [Fact]
    public void FormBooleanOptionProjector_Project_ResolvesLocalizedLabels()
    {
        var options = new FormBooleanOptionProjector().Project("it");

        Assert.Collection(
            options,
            yes => Assert.Equal(("true", "S\u00ec"), (yes.Value, yes.Label)),
            no => Assert.Equal(("false", "No"), (no.Value, no.Label)));
    }

    [Theory]
    [InlineData("de", "Ja", "Nein")]
    [InlineData("en", "Yes", "No")]
    [InlineData("fr", "Oui", "Non")]
    [InlineData("es", "S\u00ed", "No")]
    [InlineData("it", "S\u00ec", "No")]
    public void FormBooleanOptionProjector_Project_ResolvesEverySupportedLanguage(string isoCode, string expectedYes, string expectedNo)
    {
        var options = new FormBooleanOptionProjector().Project(isoCode);

        Assert.Collection(
            options,
            yes => Assert.Equal(("true", expectedYes), (yes.Value, yes.Label)),
            no => Assert.Equal(("false", expectedNo), (no.Value, no.Label)));
    }

    [Fact]
    public void FormOptionProjector_ProjectOptions_WithUnsupportedPoliteness_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FormOptionProjector().ProjectOptions(
            _factory.CreateContractShell(),
            ValueTypeKinds.Boolean,
            null,
            FieldConstraints.Empty,
            "de",
            (PolitenessLevel)99));
    }
}
