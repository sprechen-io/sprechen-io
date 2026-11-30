using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Tests.TestDoubles;
using Xunit;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Contracts.Tests.Services;

public sealed class FormSurfaceDefinitionBuilderTests
{
    private readonly FormSurfaceDefinitionBuilder _builder = new();

    [Fact]
    public void BuildFormSurfaceDefinition_WithNullContract_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _builder.BuildFormSurfaceDefinition(null!, "de", PolitenessLevel.Formal));
    }

    [Fact]
    public void BuildFormSurfaceDefinition_WhenContractContainsFields_ReturnsVariableBindingsAndResolvedMetadata()
    {
        var contract = CreateContract();

        var formProjection = _builder.BuildFormSurfaceDefinition(contract, "de", PolitenessLevel.Formal);

        Assert.Equal("entry", formProjection.EntryFieldGroupId);
        Assert.Collection(
            formProjection.Fields,
            email =>
            {
                Assert.Equal("email", email.FieldId);
                Assert.Equal("emailVar", email.VariableId);
                Assert.Equal("entry", email.FieldGroupId);
                Assert.Equal("E-Mail", email.Label);
                Assert.Equal("email", email.InputType);
                Assert.True(email.Required);
            },
            newsletter =>
            {
                Assert.Equal("newsletter", newsletter.FieldId);
                Assert.Equal("newsletterVar", newsletter.VariableId);
                Assert.Equal("boolean", newsletter.ValueTypeKind);
                Assert.Equal("select", newsletter.InputType);
                Assert.NotNull(newsletter.Options);
                Assert.Equal(2, newsletter.Options!.Count);
            });
    }

    [Fact]
    public void BuildFormSurfaceDefinition_WithNestedFieldGroups_KeepsTraversalOrder()
    {
        var contract = CreateContract();
        contract.FieldGroups =
        [
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("entry"),
                Title = new LocalizedText { ["de"] = "Entry" },
                Members =
                [
                    new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("nested") },
                    new FieldGroupMember { Kind = "field", FieldId = FieldId.From("newsletter") }
                ]
            },
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("nested"),
                Title = new LocalizedText { ["de"] = "Nested" },
                Members =
                [
                    new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") }
                ]
            }
        ];

        var formProjection = _builder.BuildFormSurfaceDefinition(contract, "de", PolitenessLevel.Formal);

        Assert.Equal(["email", "newsletter"], formProjection.Fields.Select(field => field.FieldId.Value));
        Assert.True(formProjection.FieldGroupsById.ContainsKey("entry"));
        Assert.True(formProjection.FieldGroupsById.ContainsKey("nested"));
    }

    [Fact]
    public void BuildFormSurfaceDefinition_WhenInformalPolitenessConfigured_ResolvesInformalVariants()
    {
        var contract = CreateContract();
        contract.Fields[0].Label = new LocalizedText
        {
            ["de@formal"] = "Ihre E-Mail-Adresse",
            ["de@informal"] = "Deine E-Mail-Adresse"
        };
        contract.FieldGroups[0].VoiceSummary = new LocalizedText
        {
            ["de@formal"] = "Bitte geben Sie Ihre Kontaktdaten an.",
            ["de@informal"] = "Gib deine Kontaktdaten an."
        };

        var formProjection = _builder.BuildFormSurfaceDefinition(contract, "de", PolitenessLevel.Informal);

        Assert.Equal("Deine E-Mail-Adresse", formProjection.Fields[0].Label);
        Assert.Equal("Gib deine Kontaktdaten an.", formProjection.FieldGroupsById["entry"].VoiceSummary);
    }

    [Theory]
    [InlineData(false, "Bezeichnung", "Abschnitt", "Beschreibung")]
    [InlineData(true, "email", "entry", null)]
    public void BuildFormSurfaceDefinition_UsesContractFallbackForFieldAndGroupText(
        bool strictLocalization, string expectedLabel, string expectedTitle, string? expectedDescription)
    {
        var contract = CreateContract();
        contract.StrictLocalization = strictLocalization;
        var field = contract.Fields[0];
        field.Label = new LocalizedText { ["de"] = "Standard", ["de@formal"] = " Bezeichnung " };
        field.HelpText = new LocalizedText { ["en"] = "  ", ["de"] = "Hilfe" };
        field.Placeholder = null;
        field.Examples = [null!, new LocalizedText { ["en"] = " " }, new LocalizedText { ["en"] = " Example " }];
        field.Projections = new FieldProjections
        {
            Html = new FieldHtmlProjection
            {
                AccessibleName = new LocalizedText { ["en"] = "Alternative name" },
                AccessibleDescription = new LocalizedText { ["en@formal"] = " Accessible description " }
            }
        };
        var group = contract.FieldGroups[0];
        group.Title = new LocalizedText { ["de@formal"] = " Abschnitt " };
        group.Description = new LocalizedText { ["de"] = " Beschreibung " };
        group.VoiceSummary = null;

        var surface = _builder.BuildFormSurfaceDefinition(contract, "en-GB", PolitenessLevel.Formal);

        var projectedField = surface.Fields[0];
        Assert.Equal(expectedLabel, projectedField.Label);
        Assert.Null(projectedField.HelpText);
        Assert.Null(projectedField.Placeholder);
        Assert.Equal(["Example"], projectedField.Examples);
        Assert.Equal("Accessible description", projectedField.AccessibleDescription);
        var projectedGroup = surface.FieldGroupsById["entry"];
        Assert.Equal(expectedTitle, projectedGroup.Title);
        Assert.Equal(expectedDescription, projectedGroup.Description);
        Assert.Null(projectedGroup.VoiceSummary);
    }

    [Fact]
    public void BuildFormSurfaceDefinition_WhenFieldGroupReferencesMissingField_ThrowsInvalidOperationException()
    {
        var contract = CreateContract();
        contract.FieldGroups[0].Members =
        [
            new FieldGroupMember { Kind = "field", FieldId = FieldId.From("missing") }
        ];

        Assert.Throws<InvalidOperationException>(() => _builder.BuildFormSurfaceDefinition(contract, "de", PolitenessLevel.Formal));
    }

    private static FormContract CreateContract() => ContactProfileTestData.CreateContract("sample.simple");
}
