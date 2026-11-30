namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class ControlledMicrophoneRecorder : IMicrophoneRecorder
{
    private readonly Action? _onReleaseInvoked;
    private readonly Func<Task>? _beforeReleaseCompletesAsync;
    private readonly Func<Task>? _beforeStopCompletesAsync;
    private readonly RecordingSession _recordingSession;

    private int _requestAccessCallCount;
    private int _stopCallCount;
    private int _releaseCallCount;

    public ControlledMicrophoneRecorder(
        Action? onReleaseInvoked = null,
        Func<Task>? beforeReleaseCompletesAsync = null,
        Func<Task>? beforeStopCompletesAsync = null,
        Func<int, CancellationToken, Task>? beforeStartCompletesAsync = null,
        Action<int>? afterStart = null)
    {
        _onReleaseInvoked = onReleaseInvoked;
        _beforeReleaseCompletesAsync = beforeReleaseCompletesAsync;
        _beforeStopCompletesAsync = beforeStopCompletesAsync;
        _recordingSession = new RecordingSession(beforeStartCompletesAsync, afterStart, StopRecordingAsync);
    }

    public int RequestAccessCallCount => Volatile.Read(ref _requestAccessCallCount);

    public int StartCallCount => _recordingSession.StartCallCount;

    public int StopCallCount => Volatile.Read(ref _stopCallCount);

    public int ReleaseCallCount => Volatile.Read(ref _releaseCallCount);

    public Task RequestAccessAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Increment(ref _requestAccessCallCount);
        return Task.CompletedTask;
    }

    public async Task ReleaseAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _releaseCallCount);
        _recordingSession.Clear();
        _onReleaseInvoked?.Invoke();
        if (_beforeReleaseCompletesAsync is not null)
        {
            await _beforeReleaseCompletesAsync().ConfigureAwait(false);
        }
    }

    public Task<IMicrophoneRecording> StartAsync(CancellationToken cancellationToken)
        => _recordingSession.StartAsync(cancellationToken);

    public void PushChunk(byte[] chunk)
    {
        ArgumentNullException.ThrowIfNull(chunk);

        _recordingSession.PushChunk(chunk);
    }

    public void CompleteRecording() => _recordingSession.Complete();

    private async Task StopRecordingAsync(ScriptedMicrophoneRecording recording, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Increment(ref _stopCallCount);
        if (_beforeStopCompletesAsync is not null)
        {
            await _beforeStopCompletesAsync().ConfigureAwait(false);
        }

        recording.OnStopped();
    }

    private sealed class RecordingSession
    {
        private readonly Func<int, CancellationToken, Task>? _beforeStartCompletesAsync;
        private readonly Action<int>? _afterStart;
        private readonly Func<ScriptedMicrophoneRecording, CancellationToken, Task> _stopAsync;
        private ScriptedMicrophoneRecording? _currentRecording;
        private int _startCallCount;

        public RecordingSession(
            Func<int, CancellationToken, Task>? beforeStartCompletesAsync,
            Action<int>? afterStart,
            Func<ScriptedMicrophoneRecording, CancellationToken, Task> stopAsync)
        {
            _beforeStartCompletesAsync = beforeStartCompletesAsync;
            _afterStart = afterStart;
            _stopAsync = stopAsync;
        }

        public int StartCallCount => Volatile.Read(ref _startCallCount);

        public async Task<IMicrophoneRecording> StartAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var startCall = Interlocked.Increment(ref _startCallCount);
            if (_beforeStartCompletesAsync is not null)
            {
                await _beforeStartCompletesAsync(startCall, cancellationToken).ConfigureAwait(false);
            }

            var recording = ScriptedMicrophoneRecording.Create(_stopAsync);
            recording.SetMimeType("audio/pcm");
            _currentRecording = recording;
            _afterStart?.Invoke(startCall);
            return recording;
        }

        public void Clear() => _currentRecording = null;

        public void PushChunk(byte[] chunk) => _currentRecording?.OnChunk(chunk);

        public void Complete() => _currentRecording?.OnStopped();
    }
}
