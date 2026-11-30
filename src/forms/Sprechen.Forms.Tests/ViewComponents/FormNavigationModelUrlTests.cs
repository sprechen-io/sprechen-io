using Sprechen.Forms.ViewComponents;

namespace Sprechen.Forms.Tests.ViewComponents;

[Collection(nameof(FormNavigationModelTests))]
public sealed class FormNavigationModelUrlTests
{
    [Fact]
    public void BuildFormUrl_IncludesAllRequiredParameters()
    {
        var model = new FormNavigationModel
        {
            ApplicationId = "demo-app",
            Language = "de",
            FormSequence = new[] { "form1" }
        };

        var url = model.BuildFormUrl("target-form");

        Assert.Contains("app=demo-app", url);
        Assert.Contains("form=target-form", url);
        Assert.Contains("lang=de", url);
    }

    [Fact]
    public void BuildFormUrl_OmitsStudyParametersEvenWhenProvided()
    {
        // Auch befüllte Studienangaben dürfen pid, tid, cond oder var nicht zur URL hinzufügen.
        // Clientnavigation und Eingangsprotokolle werden durch diesen Test nicht geprüft.
        var model = new FormNavigationModel
        {
            ApplicationId = "demo-app",
            Language = "de",
            ParticipantId = "P001",
            TaskId = "T01",
            Condition = "A",
            FormSequence = new[] { "form1" }
        };

        var url = model.BuildFormUrl("target-form");

        Assert.DoesNotContain("pid=", url);
        Assert.DoesNotContain("tid=", url);
        Assert.DoesNotContain("cond=", url);
        Assert.DoesNotContain("var=", url);
    }

    [Fact]
    public void BuildFormUrl_OmitsEmptyStudyParameters()
    {
        var model = new FormNavigationModel
        {
            ApplicationId = "demo-app",
            Language = "de",
            ParticipantId = "",
            TaskId = "",
            Condition = "",
            FormSequence = new[] { "form1" }
        };

        var url = model.BuildFormUrl("target-form");

        Assert.DoesNotContain("pid=", url);
        Assert.DoesNotContain("tid=", url);
        Assert.DoesNotContain("cond=", url);
        Assert.DoesNotContain("var=", url);
    }

    [Fact]
    public void BuildFormUrl_EncodesSpecialCharacters()
    {
        var model = new FormNavigationModel
        {
            ApplicationId = "app with spaces",
            Language = "de",
            FormSequence = new[] { "form1" }
        };

        var url = model.BuildFormUrl("form&special");

        Assert.Contains("app=app%20with%20spaces", url);
        Assert.Contains("form=form%26special", url);
    }

    [Fact]
    public void PreviousFormUrl_WhenHasPrevious_ReturnsValidUrl()
    {
        var model = CreateAdjacentFormUrlModel();

        Assert.NotNull(model.PreviousFormUrl);
        Assert.Contains("form=form1", model.PreviousFormUrl);
    }

    [Fact]
    public void NextFormUrl_WhenHasNext_ReturnsValidUrl()
    {
        var model = CreateAdjacentFormUrlModel();

        Assert.NotNull(model.NextFormUrl);
        Assert.Contains("form=form3", model.NextFormUrl);
    }

    private static FormNavigationModel CreateAdjacentFormUrlModel() =>
        new()
        {
            ApplicationId = "demo-app",
            CurrentFormId = "form2",
            Language = "de",
            FormSequence = new[] { "form1", "form2", "form3" }
        };
}
