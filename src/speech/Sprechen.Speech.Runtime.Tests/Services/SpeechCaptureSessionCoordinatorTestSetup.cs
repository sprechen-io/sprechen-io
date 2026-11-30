using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal sealed class SpeechCaptureSessionCoordinatorTestSetup : IAsyncDisposable
{
    internal static readonly TimeSpan SessionWaitTimeout = TimeSpan.FromSeconds(2);

    private readonly SpeechCaptureSessionCoordinator _coordinator;
    private readonly TaskCompletionSource _callbackEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _releaseCallback = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal SpeechCaptureSessionCoordinatorTestSetup()
    {
        Recorder = new ControlledMicrophoneRecorder();
        _coordinator = new SpeechCaptureSessionCoordinator(
            Recorder,
            new InMemorySpeechSampleRing(maxLookbackMs: 5_000),
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
    }

    internal ControlledMicrophoneRecorder Recorder { get; }
    internal bool IsCallbackReleased => _releaseCallback.Task.IsCompleted;

    internal Task<SpeechCaptureSessionHandle> StartSessionAsync(CancellationToken cancellationToken)
        => StartSessionAsync(static _ => { }, cancellationToken);

    internal Task<SpeechCaptureSessionHandle> StartSessionAsync(
        Action<Exception> onSessionFailed,
        CancellationToken cancellationToken = default)
        => _coordinator.EnsureSessionStartedAsync(
            static (_, _) => Task.CompletedTask,
            onSessionFailed,
            cancellationToken);

    internal async Task<SpeechCaptureSessionHandle> StartWithBlockedChunkCallbackAsync()
    {
        var session = await _coordinator.EnsureSessionStartedAsync(
            async (_, _) =>
            {
                _callbackEntered.TrySetResult();
                await _releaseCallback.Task.ConfigureAwait(false);
            },
            static _ => { },
            CancellationToken.None);

        Recorder.PushChunk([1, 2]);
        await WaitForCallbackAsync();
        return session;
    }

    internal void BlockTerminalCallback(Exception _)
    {
        _callbackEntered.TrySetResult();
        _releaseCallback.Task.GetAwaiter().GetResult();
    }

    internal Task WaitForCallbackAsync() => _callbackEntered.Task.WaitAsync(SessionWaitTimeout);

    internal void ReleaseCallback() => _releaseCallback.TrySetResult();

    internal Task StopAsync() => _coordinator.StopAsync(static _ => { }, CancellationToken.None);

    public async ValueTask DisposeAsync()
    {
        ReleaseCallback();
        await StopAsync();
        _coordinator.Dispose();
    }
}
