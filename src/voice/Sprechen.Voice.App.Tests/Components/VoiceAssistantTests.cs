using Bunit;
using Moq;
using Sprechen.Speech.TestDoubles;
using Sprechen.Voice.App.Tests.TestDoubles;
using Sprechen.Web.SpeechComponents;
using Sprechen.Voice.App.Pages;
using Sprechen.Voice.App.Services;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(VoiceAssistantTests))]
public sealed class VoiceAssistantTests : VoiceAssistantRouteTestContext
{
    [Theory]
    [InlineData("https://localhost/umfrage/x9jdln/variante/B")]
    [InlineData("https://localhost/umfrage/x9jdln/variante/X")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe/T01/variante/V0")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe/t05")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe/toolongtaskid12345")]
    [InlineData("https://localhost/umfrage/x9jdln/variante/B/aufgabe/t05")]
    [InlineData("https://localhost/umfrage/")]
    [InlineData("https://localhost/umfrage/sh0rt")]
    [InlineData("https://localhost/umfrage/x9jdln/foo/A")]
    [InlineData("https://localhost/umfrage/x9jdln/variante/a_b")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe/t05/extra")]
    [InlineData("https://localhost/umfrage/Uppercase99")]
    [InlineData("https://localhost/umfrage/x9jdln/extra/segment/here")]
    public void OnInitialized_WithClaimedMalformedUmfragePath_OmitsStartControlAndAnnouncesNonSession(string url)
    {
        var cut = RenderCutWithUrl(url);

        Assert.Empty(cut.FindAll("button.speech-surface"));
        Assert.Equal("Invalid study link", cut.Find("h1").TextContent.Trim());
        var alert = cut.Find("[role='alert']");
        Assert.Equal("assertive", alert.GetAttribute("aria-live"));
        Assert.Equal(
            "This study link is invalid. Please check the link or contact the study coordinator.",
            alert.TextContent.Trim());
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public void Home_WithClaimedMalformedUmfragePath_PassesLocalizedActionableCopyToVoiceAssistant(
        string isoCode)
    {
        var copy = new VoiceSettingsCopy();
        var cut = RenderHomeCutWithUrl("https://localhost/umfrage/sh0rt", isoCode);

        Assert.Empty(cut.FindAll("button.speech-surface"));
        Assert.Equal(copy.Chrome.GetInvalidStudyLinkHeading(isoCode), cut.Find("h1").TextContent.Trim());
        var alert = cut.Find("[role='alert']");
        Assert.Equal("assertive", alert.GetAttribute("aria-live"));
        Assert.Equal(copy.Chrome.GetInvalidStudyLinkMessage(isoCode), alert.TextContent.Trim());
    }

    [Fact]
    public void OnInitialized_WithMalformedUmfragePath_RendersPassedLocalizedInvalidStudyLinkCopy()
    {
        var copy = new VoiceSettingsCopy();
        var cut = RenderCutWithUrl(
            "https://localhost/umfrage/sh0rt",
            copy.Chrome.GetInvalidStudyLinkHeading("de"),
            copy.Chrome.GetInvalidStudyLinkMessage("de"));

        Assert.Empty(cut.FindAll("button.speech-surface"));
        Assert.Equal("Ungültiger Studienlink", cut.Find("h1").TextContent.Trim());
        Assert.Contains("Studienlink ist ungültig", cut.Find("[role='alert']").TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Not Found", cut.Find("h1").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void OnInitialized_WithRootPath_StillPresentsStartControl()
    {
        var cut = RenderCutWithUrl("https://localhost/");

        Assert.NotEmpty(cut.FindAll("button.speech-surface"));
        Assert.Empty(cut.FindAll("[role='alert']"));
    }

    [Fact]
    public void OnInitialized_WithValidUmfrageTokenPath_StillPresentsStartControl()
    {
        var cut = RenderCutWithUrl("https://localhost/umfrage/x9jdln");

        Assert.NotEmpty(cut.FindAll("button.speech-surface"));
        Assert.Empty(cut.FindAll("[role='alert']"));
    }

    [Fact]
    public void OnInitialized_WithValidUmfrageTokenPath_DoesNotShowStudySessionStatus()
    {
        var cut = RenderCutWithUrl("https://localhost/umfrage/x9jdln");

        Assert.Empty(cut.FindAll("[role='status']"));
        Assert.DoesNotContain("Studienlink", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("x9jdln", cut.Markup, StringComparison.Ordinal);
        Assert.NotEmpty(cut.FindAll("button.speech-surface"));
    }

    [Fact]
    public void OnInitialized_WithUmfrageSegmentPath_OmitsStartControlAndAnnouncesNonSession()
    {
        var cut = RenderCutWithUrl("https://localhost/umfrage/x9jdln/variante/X");

        Assert.Empty(cut.FindAll("button.speech-surface"));
        Assert.Equal("Invalid study link", cut.Find("h1").TextContent.Trim());
        Assert.Equal("assertive", cut.Find("[role='alert']").GetAttribute("aria-live"));
    }

    private IRenderedComponent<Home> RenderHomeCutWithUrl(string url, string isoCode)
    {
        var speechAssistantSessionController = new Mock<ISpeechAssistantSessionController>();
        var studyTelemetryContext = new StudyTelemetryContext();
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        _ = Services.AddSpeechInteractionSignals(messageBus);

        Services.AddSingleton(Mock.Of<IUserLanguageState>(state => state.SelectedIsoCode == isoCode));
        RegisterRouteServices(url, speechAssistantSessionController, studyTelemetryContext);

        return Render<Home>();
    }
}
