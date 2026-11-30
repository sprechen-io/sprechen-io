using Bunit;
using Moq;
using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Web.SpeechComponents;
using static Sprechen.Voice.App.Tests.Components.SpeechCaptureTextToSpeechAnnouncerFixture;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(SpeechCaptureTextToSpeechAnnouncerTests))]
public sealed class SpeechCaptureTextToSpeechAnnouncerTests : TestContext
{
    [Fact]
    public async Task OnStopped_WhenTranscriptPresent_SpeaksTranscript()
    {
        var messageBus = CreateGermanMessageBus(Services);
        var logger = RegisterLogger(Services);

        var ttsPlayer = new Mock<ITextToSpeechPlayer>();
        Services.AddSingleton(ttsPlayer.Object);

        var cut = Render<SpeechCaptureTextToSpeechAnnouncer>();

        await messageBus.PublishAsync(new SpeechCaptureStopped("de", "Hallo Welt"));

        cut.WaitForAssertion(() =>
        {
            ttsPlayer.Verify(
                player => player.SpeakAsync(
                    "Hallo Welt",
                    "de",
                    It.IsAny<CancellationToken>()),
                Times.Once);
        });
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task OnStopped_WhenTranscriptEmpty_DoesNotSpeak()
    {
        var messageBus = CreateGermanMessageBus(Services);
        RegisterLogger(Services);

        var ttsPlayer = new Mock<ITextToSpeechPlayer>();
        Services.AddSingleton(ttsPlayer.Object);

        Render<SpeechCaptureTextToSpeechAnnouncer>();

        await messageBus.PublishAsync(new SpeechCaptureStopped("de", " "));

        ttsPlayer.Verify(
            player => player.SpeakAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task OnFailed_WhenVoiceCommandDialogFails_SpeaksLocalizedFailureAnnouncement()
    {
        var messageBus = CreateGermanMessageBus(Services);
        RegisterLogger(Services);

        var ttsPlayer = new Mock<ITextToSpeechPlayer>();
        Services.AddSingleton(ttsPlayer.Object);

        var cut = Render<SpeechCaptureTextToSpeechAnnouncer>();

        await messageBus.PublishAsync(new SpeechCaptureFailed(SpeechErrorCode.VoiceCommandDialogFailed, "raw failure"));

        var expectedText = ResolveResourceText(
            VoiceInterfaceResourceIds.SpeechCaptureFailureVoiceCommandDialogFailed,
            "de");
        cut.WaitForAssertion(() =>
        {
            ttsPlayer.Verify(
                player => player.SpeakAsync(
                    expectedText,
                    "de",
                    1.0d,
                    SpokenAnnouncementKind.RecoverableFailure,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        });
    }
}
