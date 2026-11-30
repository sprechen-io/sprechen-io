using Bunit;
using Moq;
using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Web.SpeechComponents;
using static Sprechen.Voice.App.Tests.Components.SpeechCaptureTextToSpeechAnnouncerFixture;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(SpeechCaptureTextToSpeechAnnouncerTests))]
public sealed class SpeechCaptureTextToSpeechAnnouncerPlaybackFailureTests : TestContext
{
    [Fact]
    public async Task OnStopped_WhenSpeakFails_PublishesFailure()
    {
        var messageBus = CreateGermanMessageBus(Services);
        var logger = RegisterLogger(Services);

        RegisterFailingPlayer(new InvalidOperationException("boom"));

        using var subscription = SubscribeToCaptureFailure(messageBus, out var failureTcs);

        Render<SpeechCaptureTextToSpeechAnnouncer>();

        await messageBus.PublishAsync(new SpeechCaptureStopped("de", "Hallo Welt"));

        var failure = await failureTcs.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(SpeechErrorCode.Unspecified, failure.ErrorCode);
        Assert.Equal(
            ResolveResourceText(VoiceInterfaceResourceIds.SpeechCaptureTranscriptSpeakingFailed, "de"),
            failure.Message);
        Assert.DoesNotContain("boom", failure.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(logger.Entries, entry => entry.Exception?.Message == "boom");
    }

    [Fact]
    public async Task OnStopped_WhenSpeakCancelled_DoesNotPublishFailure()
    {
        var messageBus = CreateGermanMessageBus(Services);
        var logger = RegisterLogger(Services);

        var ttsPlayer = RegisterFailingPlayer(new OperationCanceledException("cancelled"));

        using var subscription = SubscribeToCaptureFailure(messageBus, out var failureTcs);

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

        var completed = await Task.WhenAny(failureTcs.Task, Task.Delay(200));
        Assert.NotSame(failureTcs.Task, completed);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task OnStopped_WhenSpeakThrowsSpeechError_PublishesFailureWithErrorCode()
    {
        var messageBus = CreateGermanMessageBus(Services);
        var logger = RegisterLogger(Services);

        RegisterFailingPlayer(new SpeechErrorException(SpeechErrorCode.ProviderFailure, "down"));

        using var subscription = SubscribeToCaptureFailure(messageBus, out var failureTcs);

        Render<SpeechCaptureTextToSpeechAnnouncer>();

        await messageBus.PublishAsync(new SpeechCaptureStopped("de", "Hallo Welt"));

        var failure = await failureTcs.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(SpeechErrorCode.ProviderFailure, failure.ErrorCode);
        Assert.Equal(
            ResolveResourceText(VoiceInterfaceResourceIds.SpeechCaptureTranscriptSpeakingFailed, "de"),
            failure.Message);
        Assert.DoesNotContain("down", failure.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(logger.Entries, entry => entry.Exception?.Message == "down");
    }

    [Fact]
    public async Task OnStopped_WhenSpeakThrowsOperationCanceled_DoesNotPublishFailure()
    {
        var messageBus = CreateGermanMessageBus(Services);
        var logger = RegisterLogger(Services);

        RegisterFailingPlayer(new OperationCanceledException("cancel"));

        using var subscription = SubscribeToCaptureFailure(messageBus, out var failureTcs);

        Render<SpeechCaptureTextToSpeechAnnouncer>();

        await messageBus.PublishAsync(new SpeechCaptureStopped("de", "Hallo Welt"));

        var completed = await Task.WhenAny(failureTcs.Task, Task.Delay(200));
        Assert.NotSame(failureTcs.Task, completed);
        Assert.Empty(logger.Entries);
    }

    private Mock<ITextToSpeechPlayer> RegisterFailingPlayer(Exception exception)
    {
        var ttsPlayer = new Mock<ITextToSpeechPlayer>();
        ttsPlayer
            .Setup(player => player.SpeakAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
        Services.AddSingleton(ttsPlayer.Object);
        return ttsPlayer;
    }

    private static IDisposable SubscribeToCaptureFailure(
        ClientMessageBus messageBus,
        out TaskCompletionSource<SpeechCaptureFailed> failureTcs)
    {
        var completion = new TaskCompletionSource<SpeechCaptureFailed>(TaskCreationOptions.RunContinuationsAsynchronously);
        failureTcs = completion;
        return messageBus.Subscribe<SpeechCaptureFailed>(message =>
        {
            completion.TrySetResult(message);
            return ValueTask.CompletedTask;
        });
    }
}
