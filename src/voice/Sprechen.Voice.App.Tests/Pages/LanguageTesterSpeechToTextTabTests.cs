using Bunit;
using Moq;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Voice.App.Pages;
using static Sprechen.Voice.App.Tests.Pages.LanguageTesterFixture;

namespace Sprechen.Voice.App.Tests.Pages;

public sealed class LanguageTesterSpeechToTextTabTests : TestContext
{
    [Fact]
    public void ToggleAsync_WhenStartedAndStopped_StreamsTranscriptsAndSendsLanguageCodeOnce()
    {
        var supportedLanguagesClient = CreateGermanAndEnglishSupportedLanguagesClient("de");

        var (client, session) = SetUpStreamingSession(
            supportedLanguagesClient.Object,
            [
                new SpeechConversationTranscriptUpdateEvent("first", null, null),
                new SpeechConversationTranscriptFinalizedEvent("second", null, null),
            ]);

        var cut = StartStreamingAndRequestStop();
        cut.WaitForAssertion(() => Assert.Contains("Start", cut.Find("button.btn").TextContent, StringComparison.Ordinal));
        cut.WaitForAssertion(() => Assert.Contains("second", cut.Markup, StringComparison.Ordinal));

        client.Verify(service => service.StartAsync("de", It.IsAny<CancellationToken>()), Times.Once);
        session.Verify(service => service.StopAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void ToggleAsync_WhenStartFails_ShowsError()
    {
        var supportedLanguagesClient = CreateGermanSupportedLanguagesClient();

        var client = new Mock<ISpeechToTextStreamingClient>(MockBehavior.Strict);
        client
            .Setup(service => service.StartAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        Services.AddSingleton(supportedLanguagesClient.Object);
        Services.AddSingleton(client.Object);

        var cut = RenderReadyToStream();
        cut.Find("button.btn").Click();

        cut.WaitForAssertion(() => Assert.Contains("boom", cut.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public void OnInitializedAsync_WhenLanguageLoadTimesOut_ShowsErrorAndFallbackLanguage()
    {
        var cut = RenderWithFailingLanguageLoad(new OperationCanceledException("timeout"));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Loading supported languages timed out.", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Using: de", cut.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void OnInitializedAsync_WhenLanguageLoadFails_ShowsErrorAndFallbackLanguage()
    {
        var cut = RenderWithFailingLanguageLoad(new InvalidOperationException("boom"));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Loading supported languages failed: boom", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Using: de", cut.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void ToggleAsync_WhenStopIsCancelled_DoesNotShowError()
    {
        var supportedLanguagesClient = CreateGermanSupportedLanguagesClient();
        SetUpStreamingSession(supportedLanguagesClient.Object, [], new OperationCanceledException("cancelled"));

        var cut = StartStreamingAndRequestStop();
        cut.WaitForAssertion(() => AssertStreamingStoppedWithoutError(cut));
    }

    [Fact]
    public void ToggleAsync_WhenStopFails_ShowsError()
    {
        var supportedLanguagesClient = CreateGermanSupportedLanguagesClient();
        SetUpStreamingSession(supportedLanguagesClient.Object, [], new InvalidOperationException("send failed"));

        var cut = StartStreamingAndRequestStop();
        cut.WaitForAssertion(() => Assert.Contains("send failed", cut.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public void ToggleAsync_WhenServerReturnsNoTranscript_CompletesWithoutError()
    {
        var supportedLanguagesClient = CreateGermanSupportedLanguagesClient();
        SetUpStreamingSession(supportedLanguagesClient.Object, []);

        var cut = StartStreamingAndRequestStop();
        cut.WaitForAssertion(() =>
        {
            AssertStreamingStoppedWithoutError(cut);
            Assert.DoesNotContain("no speech", cut.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void ToggleAsync_WhenMultipleTurnsArrive_AccumulatesTranscriptAcrossTurns()
    {
        var supportedLanguagesClient = CreateGermanSupportedLanguagesClient();

        SetUpStreamingSession(
            supportedLanguagesClient.Object,
            [
                new SpeechConversationTranscriptUpdateEvent("hallo", null, 0),
                new SpeechConversationTranscriptFinalizedEvent("hallo welt", null, 0),
                new SpeechConversationEndOfTurnEvent(0, "hallo welt"),
                new SpeechConversationTranscriptUpdateEvent("wie", null, 1),
                new SpeechConversationTranscriptFinalizedEvent("wie geht es dir", null, 1),
                new SpeechConversationEndOfTurnEvent(1, "wie geht es dir"),
            ]);

        var cut = StartStreamingAndRequestStop();
        cut.WaitForAssertion(() => Assert.Contains("Start", cut.Find("button.btn").TextContent, StringComparison.Ordinal));
        cut.WaitForAssertion(() => Assert.Contains("hallo welt wie geht es dir", cut.Markup, StringComparison.Ordinal));
    }

    private IRenderedComponent<LanguageTesterSpeechToTextTab> StartStreamingAndRequestStop()
    {
        var cut = RenderReadyToStream();

        cut.Find("button.btn").Click();
        cut.WaitForAssertion(() => Assert.Contains("Stop", cut.Find("button.btn").TextContent, StringComparison.Ordinal));

        cut.Find("button.btn").Click();
        return cut;
    }

    private IRenderedComponent<LanguageTesterSpeechToTextTab> RenderReadyToStream()
    {
        var cut = Render<LanguageTesterSpeechToTextTab>();
        cut.WaitForAssertion(() => Assert.Contains("Using:", cut.Markup, StringComparison.Ordinal));
        return cut;
    }

    private static void AssertStreamingStoppedWithoutError(IRenderedComponent<LanguageTesterSpeechToTextTab> cut)
    {
        Assert.Contains("Start", cut.Find("button.btn").TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("alert-danger", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    private (Mock<ISpeechToTextStreamingClient> Client, Mock<ISpeechToTextStreamingSession> Session)
        SetUpStreamingSession(
            ISupportedLanguagesClient supportedLanguagesClient,
            SpeechConversationEvent[] events,
            Exception? stopFailure = null)
    {
        var session = new Mock<ISpeechToTextStreamingSession>(MockBehavior.Strict);
        session
            .SetupGet(service => service.Events)
            .Returns(CreateEvents(events));
        session
            .Setup(service => service.StopAsync(It.IsAny<CancellationToken>()))
            .Returns(() => stopFailure is null ? Task.CompletedTask : Task.FromException(stopFailure));
        session
            .Setup(service => service.DisposeAsync())
            .Returns(ValueTask.CompletedTask);

        var client = new Mock<ISpeechToTextStreamingClient>(MockBehavior.Strict);
        client
            .Setup(service => service.StartAsync("de", It.IsAny<CancellationToken>()))
            .ReturnsAsync(session.Object);

        Services.AddSingleton(supportedLanguagesClient);
        Services.AddSingleton(client.Object);

        return (client, session);
    }

    private IRenderedComponent<LanguageTesterSpeechToTextTab> RenderWithFailingLanguageLoad(Exception exception)
    {
        Services.AddSingleton(CreateFailingSupportedLanguagesClient(exception).Object);
        Services.AddSingleton(Mock.Of<ISpeechToTextStreamingClient>());
        return Render<LanguageTesterSpeechToTextTab>();
    }

    private static Mock<ISupportedLanguagesClient> CreateGermanSupportedLanguagesClient()
    {
        return CreateSupportedLanguagesClient("de", new SupportedLanguage("de", "Deutsch"));
    }

    private static async IAsyncEnumerable<SpeechConversationEvent> CreateEvents(params SpeechConversationEvent[] values)
    {
        foreach (var value in values)
        {
            yield return value;
            await Task.Yield();
        }
    }
}
