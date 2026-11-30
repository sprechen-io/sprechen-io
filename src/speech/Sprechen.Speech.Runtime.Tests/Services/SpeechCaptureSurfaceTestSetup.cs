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

    internal void SetUpStartAndReadyToggle()
    {
        Assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));
        Assistant
            .Setup(service => service.ToggleVoiceInputAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantActivationState.Ready));
    }

    internal void SetUpStartFailure(Func<Exception> createException)
        => Assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(() => new ValueTask<SpeechAssistantStartOutcome>(
                Task.FromException<SpeechAssistantStartOutcome>(createException())));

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
