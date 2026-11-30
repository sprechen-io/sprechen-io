using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Contracts.Tests.FormSurfaces.Projection;

public sealed class FormAccessibilityLabelSelectorTests
{
    private readonly FormSurfaceProjectionTestContractFactory _factory = new();

    [Fact]
    public void FormAccessibilityLabelSelector_SelectsResolvedFieldText()
    {
        var contract = _factory.CreateContractShell();
        var field = _factory.CreateField("email", "emailVar", "E-Mail");
        field.HelpText = new LocalizedText { ["de"] = "Hilfe" };
        field.Placeholder = new LocalizedText { ["de"] = "Platzhalter" };
        field.Examples = [new LocalizedText { ["de"] = "beispiel@example.com" }];
        field.Projections = new FieldProjections
        {
            Html = new FieldHtmlProjection
            {
                AccessibleDescription = new LocalizedText { ["de"] = "Beschreibung" }
            }
        };
        var selector = new FormAccessibilityLabelSelector();

        Assert.Equal("E-Mail", selector.SelectLabel(contract, field, "de", PolitenessLevel.Formal));
        Assert.Equal("Hilfe", selector.SelectHelpText(contract, field, "de", PolitenessLevel.Formal));
        Assert.Equal("Platzhalter", selector.SelectPlaceholder(contract, field, "de", PolitenessLevel.Formal));
        Assert.Equal(["beispiel@example.com"], selector.SelectExamples(contract, field, "de", PolitenessLevel.Formal));
        Assert.Equal("Beschreibung", selector.SelectAccessibleDescription(contract, field, "de", PolitenessLevel.Formal));
    }

    [Fact]
    public void FormAccessibilityLabelSelector_SelectLabel_WithNullField_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new FormAccessibilityLabelSelector().SelectLabel(
            _factory.CreateContractShell(),
            null!,
            "de",
            PolitenessLevel.Formal));
    }
}
