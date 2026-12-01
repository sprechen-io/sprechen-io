using Sprechen.Forms.ViewComponents;
using static Sprechen.Forms.Tests.ViewComponents.FormNavigationTestData;

namespace Sprechen.Forms.Tests.ViewComponents;

[Collection(nameof(FormNavigationModelTests))]
public sealed class FormNavigationProgressTests
{
    [Fact]
    public void ProgressPercent_SingleForm_Returns100()
    {
        var model = new FormNavigationModel
        {
            CurrentFormId = "form1",
            FormSequence = new[] { "form1" }
        };

        Assert.Equal(100, model.ProgressPercent);
    }

    [Fact]
    public void ProgressPercent_MiddleOfThreeForms_Returns67()
    {
        var model = CreateThreeFormNavigation("form2");

        Assert.Equal(67, model.ProgressPercent);
    }

    [Fact]
    public void ProgressPercent_FirstOfThreeForms_Returns33()
    {
        var model = CreateThreeFormNavigation("form1");

        Assert.Equal(33, model.ProgressPercent);
    }

    [Fact]
    public void ProgressPercent_EmptySequence_Returns0()
    {
        var model = new FormNavigationModel
        {
            CurrentFormId = "form1",
            FormSequence = Array.Empty<string>()
        };

        Assert.Equal(0, model.ProgressPercent);
    }

    [Fact]
    public void TotalForms_ReturnsSequenceCount()
    {
        var model = new FormNavigationModel
        {
            FormSequence = new[] { "form1", "form2", "form3", "form4" }
        };

        Assert.Equal(4, model.TotalForms);
    }
}
