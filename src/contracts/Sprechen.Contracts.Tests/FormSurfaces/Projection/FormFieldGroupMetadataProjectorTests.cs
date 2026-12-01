using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;

namespace Sprechen.Contracts.Tests.FormSurfaces.Projection;

public sealed class FormFieldGroupMetadataProjectorTests
{
    private readonly FormSurfaceProjectionTestContractFactory _factory = new();

    [Fact]
    public void FormFieldGroupMetadataProjector_Project_ResolvesLocalizedMetadata()
    {
        var contract = _factory.CreateContractShell();
        var fieldGroup = new FieldGroupDefinition
        {
            FieldGroupId = FieldGroupId.From("entry"),
            Title = new LocalizedText { ["de@formal"] = "Kontakt" },
            Description = new LocalizedText { ["de"] = "Beschreibung" },
            VoiceSummary = new LocalizedText { ["de"] = "Zusammenfassung" }
        };

        var projection = new FormFieldGroupMetadataProjector().Project(contract, fieldGroup, "de", PolitenessLevel.Formal);

        Assert.Equal("entry", projection.FieldGroupId);
        Assert.Equal("Kontakt", projection.Title);
        Assert.Equal("Beschreibung", projection.Description);
        Assert.Equal("Zusammenfassung", projection.VoiceSummary);
    }

    [Fact]
    public void FormFieldGroupMetadataProjector_Project_WithNullFieldGroup_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new FormFieldGroupMetadataProjector().Project(
            _factory.CreateContractShell(),
            null!,
            "de",
            PolitenessLevel.Formal));
    }

    [Fact]
    public void FieldAndGroupTextProjection_ValidateLanguageBeforePoliteness()
    {
        var contract = _factory.CreateContractShell();
        var field = _factory.CreateField("email", "emailVar", "E-Mail");
        var fieldGroup = new FieldGroupDefinition { FieldGroupId = FieldGroupId.From("entry") };
        var selector = new FormAccessibilityLabelSelector();
        var projector = new FormFieldGroupMetadataProjector();
        Action<string, PolitenessLevel>[] projections =
        [
            (language, politeness) => selector.SelectLabel(contract, field, language, politeness),
            (language, politeness) => projector.Project(contract, fieldGroup, language, politeness)
        ];

        var invalidPoliteness = (PolitenessLevel)99;
        foreach (var project in projections)
        {
            Assert.Throws<ArgumentException>("requestedLanguage", () => project(" ", invalidPoliteness));
            var error = Assert.Throws<ArgumentOutOfRangeException>("politenessLevel", () => project("de", invalidPoliteness));
            Assert.Equal(invalidPoliteness, error.ActualValue);
        }
    }
}
