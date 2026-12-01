using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Capture;

internal sealed class LocalCaptureChunkSourceTestSetup : IAsyncDisposable
{
    private readonly SpeechCaptureLocalSessionLifecycle _lifecycle;

    internal LocalCaptureChunkSourceTestSetup(TimeSpan idleTimeout)
    {
        var setup = CaptureLifecycleTestSetup.CreateLifecycleWithCoordinators(Recorder, idleTimeout);
        _lifecycle = setup.Lifecycle;
        Dispatcher = setup.Dispatcher;
        Factory = new SpeechCaptureLocalSessionChunkSourceFactory(_lifecycle, Dispatcher);
    }

    internal ControlledMicrophoneRecorder Recorder { get; } = new();
    internal SpeechCaptureChunkDispatcher Dispatcher { get; }
    internal SpeechCaptureLocalSessionChunkSourceFactory Factory { get; }

    public ValueTask DisposeAsync() => _lifecycle.DisposeAsync();
}
