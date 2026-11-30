using static Sprechen.Forms.Tests.ViewComponents.FormNavigationTestData;

namespace Sprechen.Forms.Tests.ViewComponents;

[Collection(nameof(FormNavigationModelTests))]
public sealed class FormNavigationAdjacentFormTests
{
    [Fact]
    public void HasPrevious_WhenFirstForm_ReturnsFalse()
    {
        var model = CreateThreeFormNavigation("form1");

        Assert.False(model.HasPrevious);
    }

    [Fact]
    public void HasPrevious_WhenNotFirstForm_ReturnsTrue()
    {
        var model = CreateThreeFormNavigation("form2");

        Assert.True(model.HasPrevious);
    }

    [Fact]
    public void HasNext_WhenLastForm_ReturnsFalse()
    {
        var model = CreateThreeFormNavigation("form3");

        Assert.False(model.HasNext);
    }

    [Fact]
    public void HasNext_WhenNotLastForm_ReturnsTrue()
    {
        var model = CreateThreeFormNavigation("form2");

        Assert.True(model.HasNext);
    }

    [Fact]
    public void PreviousFormId_WhenHasPrevious_ReturnsPreviousId()
    {
        var model = CreateThreeFormNavigation("form2");

        Assert.Equal("form1", model.PreviousFormId);
    }

    [Fact]
    public void PreviousFormId_WhenNoPrevious_ReturnsNull()
    {
        var model = CreateThreeFormNavigation("form1");

        Assert.Null(model.PreviousFormId);
    }

    [Fact]
    public void NextFormId_WhenHasNext_ReturnsNextId()
    {
        var model = CreateThreeFormNavigation("form2");

        Assert.Equal("form3", model.NextFormId);
    }

    [Fact]
    public void NextFormId_WhenNoNext_ReturnsNull()
    {
        var model = CreateThreeFormNavigation("form3");

        Assert.Null(model.NextFormId);
    }
}
