using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Contracts.Tests.FormSurfaces.Projection;

public sealed class FormFieldProjectorTests
{
    private readonly FormSurfaceProjectionTestContractFactory _factory = new();

    [Fact]
    public void FormFieldProjector_Project_ComposesFieldSurface()
    {
        var contract = _factory.CreateContractShell();
        var field = _factory.CreateField("email", "emailVar", "E-Mail");
        field.HelpText = new LocalizedText { ["de"] = "Hilfe" };
        var variablesById = new Dictionary<string, VariableDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["emailVar"] = _factory.CreateVariable("emailVar", """{"kind":"string","formatHint":"email"}""")
        };
        var constraints = FieldConstraints.Empty with { Required = true, Pattern = ".+@.+" };
        var projector = CreateFieldProjector();

        var projection = projector.Project(contract, field, "entry", variablesById, constraints, "de", PolitenessLevel.Formal);

        Assert.Equal("email", projection.FieldId);
        Assert.Equal("entry", projection.FieldGroupId);
        Assert.Equal("emailVar", projection.VariableId);
        Assert.Equal("E-Mail", projection.Label);
        Assert.Equal("string", projection.ValueTypeKind);
        Assert.Equal("email", projection.InputType);
        Assert.True(projection.Required);
        Assert.True(projection.IsUserEditable);
        Assert.Equal(".+@.+", projection.Pattern);
        Assert.Equal("Hilfe", projection.HelpText);
    }

    [Theory]
    [InlineData(FieldEditability.UserEditable, true, false)]
    [InlineData(FieldEditability.ReadOnly, false, true)]
    [InlineData(FieldEditability.Computed, false, false)]
    [InlineData(FieldEditability.Unknown, false, false)]
    public void FormFieldProjector_Project_ProjectsReadOnlyDisplayExactlyForReadOnlyEditability(
        FieldEditability editability,
        bool expectedIsUserEditable,
        bool expectedIsReadOnlyDisplay)
    {
        var contract = _factory.CreateContractShell();
        var field = _factory.CreateField("instructions", "instructionsVar", "Hinweis");
        field.Editability = editability;
        var variablesById = new Dictionary<string, VariableDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["instructionsVar"] = _factory.CreateVariable("instructionsVar", """{"kind":"string"}""")
        };

        var projection = CreateFieldProjector().Project(
            contract,
            field,
            "entry",
            variablesById,
            FieldConstraints.Empty,
            "de",
            PolitenessLevel.Formal);

        Assert.Equal(expectedIsUserEditable, projection.IsUserEditable);
        Assert.Equal(expectedIsReadOnlyDisplay, projection.IsReadOnlyDisplay);
    }

    [Fact]
    public void FormFieldProjector_Project_WithUnknownVariable_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => CreateFieldProjector().Project(
            _factory.CreateContractShell(),
            _factory.CreateField("email", "emailVar", "E-Mail"),
            "entry",
            new Dictionary<string, VariableDefinition>(StringComparer.OrdinalIgnoreCase),
            FieldConstraints.Empty,
            "de",
            PolitenessLevel.Formal));
    }

    private static FormFieldProjector CreateFieldProjector()
    {
        return new FormFieldProjector(
            new FormAccessibilityLabelSelector(),
            new FormOptionProjector(),
            new FormInputTypeMapper());
    }
}
