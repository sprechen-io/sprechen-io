using Sprechen.Proto;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureSurfaceWarmupTests
{
    [Fact]
    public async Task HandlePressAsync_OnFirstStart_WarmsEarconEndpointExactlyOnceAcrossPresses()
    {
        // Earconausgabe beim ersten Start vorbereiten und nach erfolgreicher Vorbereitung nicht bei jedem Tastendruck wiederholen.
        var surface = new SpeechCaptureSurfaceTestSetup();
        var earconPlayer = new RecordingEarconPlayer();

        surface.SetUpStartAndReadyToggle();

        using var controller = surface.CreateController(earconPlayer: earconPlayer);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        Assert.Equal(1, earconPlayer.WarmupCount);
    }

    [Fact]
    public async Task HandlePressAsync_OnFirstStart_WarmsTtsOutputEndpointExactlyOnceAcrossPresses()
    {
        // Auch die TTS-Ausgabe wird beim ersten Start vorbereitet; erfolgreiches Warmup soll über weitere Tastendrücke erhalten bleiben.
        var surface = new SpeechCaptureSurfaceTestSetup();
        var pcmAudioPlayer = new RecordingPcmAudioPlayer();

        surface.SetUpStartAndReadyToggle();

        using var controller = surface.CreateController(pcmAudioPlayer: pcmAudioPlayer);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        Assert.Equal(1, pcmAudioPlayer.WarmupCount);
    }

    [Fact]
    public async Task HandlePressAsync_WhenTtsWarmupFails_PublishesFailedAndRetriesBeforeReady()
    {
        // Fehlgeschlagenes Warmup verhindert Ready und muss beim nächsten Startversuch erneut ausgeführt werden.
        var surface = new SpeechCaptureSurfaceTestSetup();
        var pcmAudioPlayer = new Mock<IPcmAudioPlayer>(MockBehavior.Strict);
        var activationStates = new List<SpeechAssistantActivationState>();
        var failures = new List<SpeechCaptureFailed>();

        using var activationSubscription = surface.SubscribeToActivationStates(activationStates.Add);
        using var failureSubscription = surface.SubscribeToFailures(failures.Add);

        var warmupFailure = new SpeechErrorException(
            SpeechErrorCode.ProviderFailure,
            "NotAllowedError while keep-alive floor was unavailable");
        pcmAudioPlayer
            .SetupSequence(player => player.WarmupAsync(CancellationToken.None))
            .Returns(new ValueTask(Task.FromException(warmupFailure)))
            .Returns(ValueTask.CompletedTask);
        surface.Assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

        using var controller = surface.CreateController(pcmAudioPlayer: pcmAudioPlayer.Object);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        pcmAudioPlayer.Verify(player => player.WarmupAsync(CancellationToken.None), Times.Exactly(2));
        surface.Assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        surface.Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
        Assert.Equal(
            [
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Failed,
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready
            ],
            activationStates);
        var failure = Assert.Single(failures);
        Assert.Equal(
            SpeechErrorCode.Unspecified,
            failure.ErrorCode); // Allgemeiner Startfehler statt eines Fehlers während laufender Erkennung.
        Assert.Contains("NotAllowedError", failure.Message, StringComparison.Ordinal);
    }
}
