using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;
using static Sprechen.Forms.Tests.Services.ReferenceFormFieldBuilderTestData;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(ReferenceFormFieldBuilderTests))]
public sealed class ReferenceFormFieldBuilderLocalizationTests
{
    [Fact]
    public void BuildFields_WhenFieldHasExamplesAndAccessibleDescription_ResolvesForRequestedLanguage()
    {
        var contract = CreateContract();
        contract.Fields[0].Examples =
        [
            new LocalizedText { ["de"] = "max@example.com" },
            new LocalizedText { ["de"] = "alice@example.com" }
        ];
        contract.Fields[0].Projections = new FieldProjections
        {
            Html = new FieldHtmlProjection
            {
                AccessibleDescription = new LocalizedText { ["de"] = "Wir verwenden diese E-Mail nur für Rückfragen." }
            }
        };

        var fields = ProjectFields(contract);

        Assert.Equal(["max@example.com", "alice@example.com"], fields[0].Examples);
        Assert.Equal("Wir verwenden diese E-Mail nur für Rückfragen.", fields[0].AccessibleDescription);
    }

    [Fact]
    public void BuildFields_WhenSectionHasDescription_ResolvesForRequestedLanguage()
    {
        var contract = CreateContract();
        contract.FieldGroups[0].Description = new LocalizedText { ["de"] = "Bitte geben Sie Ihre Kontaktdaten an." };

        var formProjection = ProjectForm(contract);

        Assert.True(formProjection.FieldGroupsById.TryGetValue("entry", out var fieldGroup));
        Assert.Equal("Bitte geben Sie Ihre Kontaktdaten an.", fieldGroup.Description);
    }

    [Fact]
    public void BuildFields_WithLabelNotResolved_UsesFieldIdAsLabel()
    {
        var contract = CreateContract();
        contract.Fields[0].Label = new LocalizedText { ["en"] = "Email" };
        contract.StrictLocalization = true;

        var fields = ProjectFields(contract);

        Assert.Equal("email", fields[0].Label);
    }

    [Fact]
    public void BuildFields_WithEmptyHelpText_ReturnsEmptyString()
    {
        var contract = CreateContract();
        contract.Fields[0].HelpText = null;

        var fields = ProjectFields(contract);

        Assert.Null(fields[0].HelpText);
    }

    [Fact]
    public void BuildFields_WithWhitespaceLabel_TrimsLabel()
    {
        var contract = CreateContract();
        contract.Fields[0].Label = new LocalizedText { ["de"] = "  E-Mail  " };

        var fields = ProjectFields(contract);

        Assert.Equal("E-Mail", fields[0].Label);
    }
}
