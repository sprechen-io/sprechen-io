using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal sealed class SpeechCaptureSurfaceTestSetup
{
    private readonly ClientMessageBus _messageBus;
    private readonly ClientMessageBusSpeechInteractionSignals _feedback;

    internal SpeechCaptureSurfaceTestSetup()
    {
        Assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        _messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        _feedback = new ClientMessageBusSpeechInteractionSignals(_messageBus);
        Logger = new RecordingLogger<SpeechCaptureSurfaceController>();
    }

    internal Mock<ISpeechAssistantService> Assistant { get; }
    internal RecordingLogger<SpeechCaptureSurfaceController> Logger { get; }
    internal List<SpeechAssistantActivationState> ActivationStates { get; } = [];
    internal List<SpeechCaptureFailed> Failures { get; } = [];

    internal IDisposable RecordActivationStates() => SubscribeToActivationStates(ActivationStates.Add);

    internal IDisposable RecordFailures() => SubscribeToFailures(Failures.Add);

    internal IDisposable SubscribeToActivationStates(Action<SpeechAssistantActivationState> onChange)
        => _messageBus.Subscribe<SpeechAssistantActivationStateChanged>(message =>
        {
            onChange(message.State);
            return ValueTask.CompletedTask;
        });

    internal IDisposable SubscribeToFailures(Action<SpeechCaptureFailed> onFailure)
        => _messageBus.Subscribe<SpeechCaptureFailed>(message =>
        {
            onFailure(message);
            return ValueTask.CompletedTask;
        });

    internal void SetUpSuccessfulStart()
        => Assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

    internal void SetUpSuccessfulStart(MockSequence sequence)
        => Assistant.InSequence(sequence)
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

    internal void SetUpStartupRetry(ValueTask<SpeechAssistantStartOutcome> firstStart)
        => Assistant
            .SetupSequence(service => service.StartAsync(CancellationToken.None))
            .Returns(firstStart)
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

    internal void VerifyStartWithoutToggling(Times starts)
    {
        Assistant.Verify(service => service.StartAsync(CancellationToken.None), starts);
        Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
    }

    internal void SetUpStartAndReadyToggle()
    {
        SetUpSuccessfulStart();
        Assistant
            .Setup(service => service.ToggleVoiceInputAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantActivationState.Ready));
    }

    internal void SetUpStartFailure(Func<Exception> createException)
        => Assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(() => new ValueTask<SpeechAssistantStartOutcome>(
                Task.FromException<SpeechAssistantStartOutcome>(createException())));

    internal static async Task PressTwiceAsync(SpeechCaptureSurfaceController controller)
    {
        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);
    }

    internal SpeechCaptureSurfaceController CreateController(
        IMicrophoneRecorder? microphoneRecorder = null,
        IEarconPlayer? earconPlayer = null,
        IPcmAudioPlayer? pcmAudioPlayer = null)
        => new(
            Assistant.Object,
            _feedback,
            microphoneRecorder ?? new ControlledMicrophoneRecorder(),
            earconPlayer ?? new RecordingEarconPlayer(),
            pcmAudioPlayer ?? new RecordingPcmAudioPlayer(),
            Logger);
}
