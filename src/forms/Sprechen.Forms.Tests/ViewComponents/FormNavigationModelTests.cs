using Sprechen.Forms.ViewComponents;
using static Sprechen.Forms.Tests.ViewComponents.FormNavigationTestData;

namespace Sprechen.Forms.Tests.ViewComponents;

[Collection(nameof(FormNavigationModelTests))]
public sealed class FormNavigationModelTests
{
    [Fact]
    public void CurrentIndex_WhenFormInSequence_ReturnsCorrectIndex()
    {
        var model = CreateThreeFormNavigation("form2");

        Assert.Equal(1, model.CurrentIndex);
    }

    [Fact]
    public void CurrentIndex_WhenFormNotInSequence_ReturnsMinusOne()
    {
        var model = CreateThreeFormNavigation("unknown");

        Assert.Equal(-1, model.CurrentIndex);
    }

    [Fact]
    public void CurrentIndex_WhenSequenceEmpty_ReturnsMinusOne()
    {
        var model = new FormNavigationModel
        {
            CurrentFormId = "form1",
            FormSequence = Array.Empty<string>()
        };

        Assert.Equal(-1, model.CurrentIndex);
    }

    [Fact]
    public void CurrentFormNumber_ReturnsOneBasedIndex()
    {
        var model = CreateThreeFormNavigation("form2");

        Assert.Equal(2, model.CurrentFormNumber);
    }

    [Fact]
    public void IsLastForm_WhenLastForm_ReturnsTrue()
    {
        var model = CreateThreeFormNavigation("form3");

        Assert.True(model.IsLastForm);
    }

    [Fact]
    public void IsLastForm_WhenNotLastForm_ReturnsFalse()
    {
        var model = CreateThreeFormNavigation("form1");

        Assert.False(model.IsLastForm);
    }

    [Fact]
    public void IsFirstForm_WhenFirstForm_ReturnsTrue()
    {
        var model = CreateThreeFormNavigation("form1");

        Assert.True(model.IsFirstForm);
    }

    [Theory]
    [InlineData("FORM1", "form1", true)]
    [InlineData("Form1", "form1", true)]
    [InlineData("form1", "FORM1", true)]
    public void CurrentIndex_IsCaseInsensitive(string currentFormId, string sequenceFormId, bool shouldMatch)
    {
        var model = new FormNavigationModel
        {
            CurrentFormId = currentFormId,
            FormSequence = new[] { sequenceFormId, "form2" }
        };

        if (shouldMatch)
        {
            Assert.Equal(0, model.CurrentIndex);
        }
        else
        {
            Assert.Equal(-1, model.CurrentIndex);
        }
    }
}
