using Moq;
using static Sprechen.Speech.Runtime.Tests.Capture.ContinuousSegmentStreamSourceTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

[Collection(nameof(ContinuousSegmentStreamSourceTests))]
public sealed class ContinuousSegmentStreamSourceSessionTests
{
    [Fact]
    public async Task CaptureNextSegmentAsync_WhenSessionEndedBetweenCaptures_ReacquiresBeforeRetry()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var (source, lifecycle) = CreateSubject(recorder, TimeSpan.FromSeconds(30));

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        await using var sourceCleanup = new AsyncCleanup(() => source.DisposeAsync());

        await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);
        recorder.CompleteRecording();

        var capture = source.CaptureNextSegmentAsync(CancellationToken.None);
        await WaitUntilAsync(() => recorder.StartCallCount == 2, TimeSpan.FromSeconds(2));

        for (var i = 0; i < 10; i++)
        {
            recorder.PushChunk(MakeSpeech(20));
        }

        for (var i = 0; i < 60; i++)
        {
            recorder.PushChunk(MakeSilence(20));
        }

        var captured = await capture.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(captured.Chunks);
        Assert.Equal(2, recorder.StartCallCount);
    }

    [Fact]
    public async Task CaptureNextSegmentAsync_WhenChunkStreamStalls_ReleasesSessionBeforeRetry()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var (source, lifecycle) = CreateSubject(
            recorder,
            TimeSpan.FromSeconds(30),
            chunkLivenessTimeout: TimeSpan.FromMilliseconds(50));

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        await using var sourceCleanup = new AsyncCleanup(() => source.DisposeAsync());

        await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);

        await Assert.ThrowsAsync<SpeechCaptureStreamStalledException>(() =>
            source.CaptureNextSegmentAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.Equal(1, recorder.ReleaseCallCount);

        using var retryCancellation = new CancellationTokenSource();
        var retry = source.CaptureNextSegmentAsync(retryCancellation.Token);
        await WaitUntilAsync(() => recorder.StartCallCount == 2, TimeSpan.FromSeconds(2));

        retryCancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            retry.WaitAsync(TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public async Task CaptureNextSegmentAsync_WhenReplacementImmediatelyEmitsAudio_PreservesItsFirstChunks()
    {
        ControlledMicrophoneRecorder? recorder = null;
        recorder = new ControlledMicrophoneRecorder(afterStart: startCall =>
        {
            if (startCall != 2)
            {
                return;
            }

            for (var index = 0; index < 10; index++)
            {
                recorder!.PushChunk(MakeSpeech(20));
            }

            for (var index = 0; index < 60; index++)
            {
                recorder!.PushChunk(MakeSilence(20));
            }
        });
        var (source, lifecycle) = CreateSubject(recorder, TimeSpan.FromSeconds(30));

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        await using var sourceCleanup = new AsyncCleanup(() => source.DisposeAsync());

        await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);
        recorder.CompleteRecording();

        var captured = await source.CaptureNextSegmentAsync(CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotEmpty(captured.Chunks);
        Assert.Contains(captured.Chunks.SelectMany(chunk => chunk), sample => sample != 0);
        Assert.Equal(2, recorder.StartCallCount);
    }

    [Fact]
    public async Task BeginListeningAsync_WhenTheMicrophoneCannotBeAcquired_CarriesTheAcquisitionFailureAsItsCause()
    {
        // Die innere Ursache muss erhalten bleiben, damit ein fehlendes Gerät
        // eine passende Rückmeldung statt einer allgemeinen technischen Fehlermeldung erhält.
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.DeviceNotFound));
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var (source, lifecycle) = CreateSubject(recorder.Object, TimeSpan.FromSeconds(30));

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        await using var sourceCleanup = new AsyncCleanup(() => source.DisposeAsync());

        var exception = await Assert.ThrowsAsync<ContinuousSegmentStreamUnavailableException>(() =>
            source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None).AsTask());

        var cause = FindAcquisitionCause(exception);
        Assert.NotNull(cause);
        Assert.Equal(MicrophoneAcquisitionFailureCode.DeviceNotFound, cause.Code);
        recorder.Verify(candidate => candidate.StartAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CaptureNextSegmentAsync_WhenReacquisitionFailsAfterTheSessionEnded_CarriesTheAcquisitionFailureAsItsCause()
    {
        var recorder = new ControlledMicrophoneRecorder(
            beforeStartCompletesAsync: (startCall, _) => startCall == 2
                ? Task.FromException(new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.PermissionDenied))
                : Task.CompletedTask);
        var (source, lifecycle) = CreateSubject(recorder, TimeSpan.FromSeconds(30));

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        await using var sourceCleanup = new AsyncCleanup(() => source.DisposeAsync());

        await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);
        recorder.CompleteRecording();

        var exception = await Assert.ThrowsAsync<ContinuousSegmentStreamUnavailableException>(() =>
            source.CaptureNextSegmentAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5)));

        var cause = FindAcquisitionCause(exception);
        Assert.NotNull(cause);
        Assert.Equal(MicrophoneAcquisitionFailureCode.PermissionDenied, cause.Code);
        Assert.Equal(2, recorder.StartCallCount);
    }

    private static MicrophoneAcquisitionException? FindAcquisitionCause(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is MicrophoneAcquisitionException acquisition)
            {
                return acquisition;
            }
        }

        return null;
    }
}
