using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.ApplicationMatcherTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(ApplicationMatcherTests))]
public sealed class ApplicationMatcherSearchTests
{
    private readonly ApplicationMatcher _matcher = new();

    [Fact]
    public void Search_EmptyQuery_ReturnsAll()
    {
        var apps = CreateTestApplications();

        var result = _matcher.Search(apps, null);

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void Search_WhitespaceQuery_ReturnsAll()
    {
        var apps = CreateTestApplications();

        var result = _matcher.Search(apps, "   ");

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void Search_ByDisplayName_FindsMatch()
    {
        var apps = CreateTestApplications();

        var result = _matcher.Search(apps, "Short");

        Assert.Single(result);
        Assert.Equal("short-form", result[0].Id);
    }

    [Fact]
    public void Search_ByDescription_FindsMatch()
    {
        var apps = CreateTestApplications();

        var result = _matcher.Search(apps, "address");

        Assert.Single(result);
        Assert.Equal("address-form", result[0].Id);
    }

    [Fact]
    public void Search_ByTag_FindsMatch()
    {
        var apps = CreateTestApplications();

        var result = _matcher.Search(apps, "demo");

        Assert.Single(result);
        Assert.Equal("short-form", result[0].Id);
    }

    [Fact]
    public void Search_ById_FindsMatch()
    {
        var apps = CreateTestApplications();

        var result = _matcher.Search(apps, "contact");

        Assert.Single(result);
        Assert.Equal("contact-form", result[0].Id);
    }

    [Fact]
    public void Search_NoMatch_ReturnsEmpty()
    {
        var apps = CreateTestApplications();

        var result = _matcher.Search(apps, "nonexistent");

        Assert.Empty(result);
    }

    [Fact]
    public void Search_PunctuationOnlyQuery_ReturnsEmpty()
    {
        var apps = CreateTestApplications();

        var result = _matcher.Search(apps, "...");

        Assert.Empty(result);
    }

    [Fact]
    public void Search_CaseInsensitive()
    {
        var apps = CreateTestApplications();

        var result = _matcher.Search(apps, "SHORT");

        Assert.Single(result);
        Assert.Equal("short-form", result[0].Id);
    }
}
