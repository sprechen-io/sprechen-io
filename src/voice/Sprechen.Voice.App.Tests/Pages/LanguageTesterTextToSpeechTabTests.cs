using Bunit;
using Moq;
using Sprechen.Voice.App.Pages;
using static Sprechen.Voice.App.Tests.Pages.LanguageTesterFixture;

namespace Sprechen.Voice.App.Tests.Pages;

public sealed class LanguageTesterTextToSpeechTabTests : TestContext
{
    [Fact]
    public void OnInitializedAsync_WhenLanguagesLoaded_RendersSelectOptions()
    {
        var cut = RenderWithLanguages(CreateGermanAndEnglishSupportedLanguagesClient("en").Object);

        cut.WaitForAssertion(() =>
        {
            var options = cut.FindAll("#lang option");
            Assert.Contains(options, o => o.GetAttribute("value") == "de");
            Assert.Contains(options, o => o.GetAttribute("value") == "en");
        });
    }

    [Fact]
    public async Task TextToSpeechAsync_WhenSubmitted_SpeaksWithSelectedLanguage()
    {
        var supportedLanguagesClient = CreateGermanAndEnglishSupportedLanguagesClient("en");
        var ttsPlayer = new Mock<ITextToSpeechPlayer>();
        var cut = RenderWithLanguages(supportedLanguagesClient.Object, ttsPlayer.Object);

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#lang")));

        cut.Find("#text").Change("Hello");
        cut.Find("#lang").Change("de");
        await cut.Find("form").SubmitAsync();

        ttsPlayer.Verify(
            player => player.SpeakAsync(
                "Hello",
                "de",
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void OnInitializedAsync_WhenLanguageLoadFails_ShowsError()
    {
        var cut = RenderWithLanguages(CreateFailingSupportedLanguagesClient(new InvalidOperationException("down")).Object);

        cut.WaitForAssertion(() => Assert.Contains("Loading supported languages failed", cut.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TextToSpeechAsync_WhenTextIsWhitespace_ShowsError()
    {
        var cut = RenderWithLanguages(CreateGermanAndEnglishSupportedLanguagesClient("de").Object);

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#lang")));

        cut.Find("#text").Change("  ");
        await cut.Find("form").SubmitAsync();

        cut.WaitForAssertion(() => Assert.Contains("TextToSpeech failed: Text is required.", cut.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TextToSpeechAsync_WhenSupportedLanguagesMissing_ShowsError()
    {
        var cut = RenderWithLanguages(CreateSupportedLanguagesClient("de", Array.Empty<SupportedLanguage>()).Object);

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#text")));

        cut.Find("#text").Change("Hello");
        await cut.Find("form").SubmitAsync();

        cut.WaitForAssertion(() => Assert.Contains("Supported languages are not available.", cut.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TextToSpeechAsync_WhenPlayerIsCancelled_DoesNotShowError()
    {
        var cut = RenderWithFailingPlayer(new OperationCanceledException("cancelled"));

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#lang")));

        cut.Find("#text").Change("Hello");
        await cut.Find("form").SubmitAsync();

        cut.WaitForAssertion(() => Assert.DoesNotContain("alert-danger", cut.Markup, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task TextToSpeechAsync_WhenPlayerThrows_ShowsError()
    {
        var cut = RenderWithFailingPlayer(new SpeechErrorException(SpeechErrorCode.ProviderFailure, "boom"));

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#lang")));

        cut.Find("#text").Change("Hello");
        await cut.Find("form").SubmitAsync();

        cut.WaitForAssertion(() => Assert.Contains("TextToSpeech failed: boom", cut.Markup, StringComparison.Ordinal));
    }

    private IRenderedComponent<LanguageTesterTextToSpeechTab> RenderWithLanguages(
        ISupportedLanguagesClient supportedLanguagesClient,
        ITextToSpeechPlayer? player = null)
    {
        Services.AddSingleton(supportedLanguagesClient);
        Services.AddSingleton(player ?? Mock.Of<ITextToSpeechPlayer>());
        return Render<LanguageTesterTextToSpeechTab>();
    }

    private IRenderedComponent<LanguageTesterTextToSpeechTab> RenderWithFailingPlayer(Exception exception)
    {
        var supportedLanguagesClient = CreateGermanAndEnglishSupportedLanguagesClient("de");
        var player = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        player
            .Setup(p => p.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
        return RenderWithLanguages(supportedLanguagesClient.Object, player.Object);
    }
}
