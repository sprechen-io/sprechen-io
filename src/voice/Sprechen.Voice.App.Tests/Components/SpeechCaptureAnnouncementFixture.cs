using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Speech.TestDoubles;
using Sprechen.Web.SpeechComponents;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Components;

internal static class SpeechCaptureAnnouncementFixture
{
    public static ClientMessageBus CreateGermanMessageBus(IServiceCollection services)
    {
        var (messageBus, _) = services.RegisterSpeechInteractionSignals();
        var state = new UserLanguageState();
        state.SetSelectedIsoCode("de");
        services.AddSingleton<IUserLanguageState>(state);
        return messageBus;
    }

    public static RecordingLogger<SpeechCaptureTextToSpeechAnnouncer> RegisterTranscriptLogger(IServiceCollection services)
    {
        var logger = new RecordingLogger<SpeechCaptureTextToSpeechAnnouncer>();
        services.AddSingleton<ILogger<SpeechCaptureTextToSpeechAnnouncer>>(_ => logger);
        return logger;
    }

    public static Mock<ITextToSpeechPlayer> RegisterTranscriptPlayer(
        IServiceCollection services,
        Exception? playbackFailure = null)
    {
        var ttsPlayer = new Mock<ITextToSpeechPlayer>();
        if (playbackFailure is not null)
        {
            ttsPlayer
                .Setup(player => player.SpeakAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(playbackFailure);
        }
        services.AddSingleton(ttsPlayer.Object);
        return ttsPlayer;
    }

    public static (ClientMessageBus Bus,
        RecordingLogger<SpeechCaptureTextToSpeechAnnouncer> Logger,
        Mock<ITextToSpeechPlayer> Player) ArrangeGermanTranscriptPlayback(
        IServiceCollection services,
        Exception playbackFailure)
    {
        var bus = CreateGermanMessageBus(services);
        var logger = RegisterTranscriptLogger(services);
        var player = RegisterTranscriptPlayer(services, playbackFailure);
        return (bus, logger, player);
    }

    public static string ResolveResourceText(string resourceId, string isoCode)
    {
        Assert.True(VoiceInterfaceModelCatalog.Resources.TryGetResourceText(resourceId, isoCode, out var text));
        return text;
    }
}
