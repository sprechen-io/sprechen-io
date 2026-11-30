using System.Text.Json;
using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Contracts.Tests.FormSurfaces.Projection;

public sealed class FormConstraintProjectorTests
{
    private readonly FormSurfaceProjectionTestContractFactory _factory = new();

    [Fact]
    public void FormConstraintProjector_ProjectByFieldId_MergesSupportedUnconditionalFieldConstraints()
    {
        var contract = _factory.CreateContractShell();
        var field = _factory.CreateField("email", "emailVar", "E-Mail");
        field.FieldConstraints =
        [
            _factory.CreateConstraint(
                "email-max",
                "email",
                ConstraintKinds.MaxLength,
                new Dictionary<string, JsonElement> { [ConstraintPropertyNames.MaxLength] = _factory.ParseJsonElement("80") })
        ];
        var conditional = _factory.CreateConstraint(
            "email-conditional",
            "email",
            ConstraintKinds.Pattern,
            new Dictionary<string, JsonElement> { [ConstraintPropertyNames.Pattern] = _factory.ParseJsonElement("\"ignored\"") });
        conditional.When = _factory.ParseJsonElement("""{"kind":"literal","value":true}""");
        contract.Constraints =
        [
            _factory.CreateConstraint("email-required", "email", ConstraintKinds.Required, new Dictionary<string, JsonElement>()),
            _factory.CreateConstraint(
                "email-pattern",
                "email",
                ConstraintKinds.Pattern,
                new Dictionary<string, JsonElement> { [ConstraintPropertyNames.Pattern] = _factory.ParseJsonElement("\"^[^@]+$\"") }),
            conditional
        ];
        var fieldsById = new Dictionary<string, FieldDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["email"] = field
        };

        var variablesById = new Dictionary<string, VariableDefinition>(StringComparer.Ordinal)
        {
            ["emailVar"] = _factory.CreateVariable("emailVar", """{"kind":"string"}""")
        };

        var constraints = new FormConstraintProjector().ProjectByFieldId(contract, fieldsById, variablesById);

        var emailConstraints = Assert.Single(constraints);
        Assert.Equal("email", emailConstraints.Key);
        Assert.True(emailConstraints.Value.Required);
        Assert.Equal("^[^@]+$", emailConstraints.Value.Pattern);
        Assert.Equal(80, emailConstraints.Value.MaxLength);
    }

    [Fact]
    public void FormConstraintProjector_ProjectByFieldId_WithNullContract_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new FormConstraintProjector().ProjectByFieldId(
            null!,
            new Dictionary<string, FieldDefinition>(),
            new Dictionary<string, VariableDefinition>()));
    }
}
