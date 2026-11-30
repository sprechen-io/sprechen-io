using Microsoft.Extensions.Time.Testing;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class ActiveSegmentCoordinatorLivenessTests
{
    [Fact]
    public async Task CaptureNextSegmentAsync_WhenNoChunkEverArrives_FailsWithStallAfterLivenessWindow()
    {
        using var setup = new ActiveSegmentCoordinatorTestSetup(TimeSpan.FromMilliseconds(200));
        setup.Coordinator.ResetToLiveEdge();

        // Ohne äußere Zeitgrenze muss ausbleibendes Audio über die eigene Überwachung zum Fehler führen.
        var capture = setup.StartCapture();
        await Assert.ThrowsAsync<SpeechCaptureStreamStalledException>(
            () => capture.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task CaptureNextSegmentAsync_WhenChunksStopMidUtterance_FailsWithStallAfterLivenessWindow()
    {
        using var setup = new ActiveSegmentCoordinatorTestSetup(TimeSpan.FromMilliseconds(200));
        setup.Coordinator.ResetToLiveEdge();

        var capture = setup.StartCapture();

        // Nach Sprachbeginn kommen keine weiteren Blöcke und kein Endsignal; dies simuliert einen Stillstand während der Äußerung.
        await setup.ProcessChunksAsync(count: 8, sampleValue: 1000);

        await Assert.ThrowsAsync<SpeechCaptureStreamStalledException>(
            () => capture.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task ProcessChunkAsync_WhenSpeechOnsetTraceNeverReturns_StillCompletesHealthyCapture()
    {
        var debugConsole = new MessageBlockingBrowserDebugConsole("speech onset confirmed");
        using var setup = new ActiveSegmentCoordinatorTestSetup(TimeSpan.FromSeconds(1), debugConsole);
        setup.Coordinator.ResetToLiveEdge();

        var capture = setup.StartCapture();
        await debugConsole.CaptureArmed.Task.WaitAsync(TimeSpan.FromSeconds(2));

        await setup.ProcessChunksAsync(count: 20, sampleValue: 1000);

        await debugConsole.BlockingWriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

        await setup.ProcessChunksAsync(count: 80, sampleValue: 0);

        try
        {
            var utterance = await capture.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.NotEmpty(utterance.Chunks);
        }
        finally
        {
            debugConsole.ContinueBlockingWrite.TrySetResult();
        }
    }

    [Fact]
    public async Task AwaitAsync_WhenAChunkArrivesAtTheDeadline_ReportsAStallWithoutWaitingForDiagnostics()
    {
        var clock = new FakeTimeProvider();
        var timeout = TimeSpan.FromSeconds(1);
        var debugConsole = new FirstWriteBlockingBrowserDebugConsole();
        var guard = new CaptureChunkLivenessGuard(timeout, debugConsole, "capture stalled", clock);
        var capture = NewCapture();
        var guardedCapture = guard.AwaitAsync(capture.Task, capture.TrySetException, CancellationToken.None);

        try
        {
            clock.Advance(timeout);
            guard.ObserveChunk();
            await debugConsole.FirstWriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

            await Assert.ThrowsAsync<SpeechCaptureStreamStalledException>(
                () => guardedCapture.WaitAsync(TimeSpan.FromSeconds(2)));
        }
        finally
        {
            debugConsole.ContinueFirstWrite.TrySetResult();
        }
    }

    [Fact]
    public async Task AwaitAsync_WhenCaptureCompletesAtTheDeadline_KeepsTheCaptureResult()
    {
        var clock = new FakeTimeProvider();
        var timeout = TimeSpan.FromSeconds(1);
        var guard = new CaptureChunkLivenessGuard(timeout, new NoOpBrowserDebugConsole(), "capture stalled", clock);
        var capture = NewCapture();
        var guardedCapture = guard.AwaitAsync(capture.Task, capture.TrySetException, CancellationToken.None);
        var expected = new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [new byte[] { 1 }]);

        Assert.True(capture.TrySetResult(expected));
        clock.Advance(timeout);

        Assert.Same(expected, await guardedCapture.WaitAsync(TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public async Task AwaitAsync_WhenCancelled_StopsObservingAndCanBeReused()
    {
        var clock = new FakeTimeProvider();
        var timeout = TimeSpan.FromSeconds(1);
        var guard = new CaptureChunkLivenessGuard(timeout, new NoOpBrowserDebugConsole(), "capture stalled", clock);
        var capture = NewCapture();
        using var cancellation = new CancellationTokenSource();
        var cancelled = guard.AwaitAsync(capture.Task, capture.TrySetException, cancellation.Token);
        guard.ObserveChunk();

        cancellation.Cancel();
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => cancelled.WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.False(capture.Task.IsCompleted);

        clock.Advance(timeout);
        var restarted = NewCapture();
        var next = guard.AwaitAsync(restarted.Task, restarted.TrySetException, CancellationToken.None);
        Assert.False(next.IsCompleted);
        clock.Advance(timeout);

        await Assert.ThrowsAsync<SpeechCaptureStreamStalledException>(() => next.WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.False(capture.Task.IsCompleted);
    }

    private static TaskCompletionSource<CapturedSpeechAudio> NewCapture() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
