using Moq;
using static Sprechen.Speech.Runtime.Tests.Capture.CaptureLifecycleTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class SpeechCaptureTerminalReleaseTests
{
    [Fact]
    public async Task StopAsync_WithCancelledCaller_StillStartsTerminalRelease()
    {
        var (recorder, stopEntered, continueStop) = CreateRecorderWithBlockedStop();
        await using var lifecycle = CreateLifecycle(recorder, TimeSpan.FromSeconds(30));
        await using var lease = await lifecycle.AcquireAsync(CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var stop = lifecycle.StopAsync(cancellation.Token);
        await stopEntered.WaitAsync(TimeSpan.FromSeconds(2));
        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stop);
        }
        finally
        {
            continueStop.TrySetResult();
        }

        await WaitUntilAsync(() => recorder.ReleaseCallCount == 1, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task StopAsync_WhenBrowserDisconnectCancels_StillCompletesTerminalRelease()
    {
        var recording = CreatePcmRecordingMock();
        recording
            .Setup(candidate => candidate.DisposeAsync())
            .Returns(ValueTask.FromException(new OperationCanceledException("browser disconnected")));
        var recorder = CreateRecorderMock(recording.Object);
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        await using var lifecycle = CreateLifecycle(recorder.Object, TimeSpan.FromSeconds(30));

        await using (await lifecycle.AcquireAsync(CancellationToken.None))
        {
        }

        await lifecycle.StopAsync(CancellationToken.None);

        recorder.Verify(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StopAsync_SerializesNewAcquireThroughConfirmedTerminalRelease()
    {
        var (recorder, disconnectStarted, continueDisconnect) = CreateRecorderWithBlockedStop();
        await using var lifecycle = CreateLifecycle(recorder, TimeSpan.FromSeconds(30));
        await using var firstLease = await lifecycle.AcquireAsync(CancellationToken.None);

        var stop = lifecycle.StopAsync(CancellationToken.None);
        await disconnectStarted.WaitAsync(TimeSpan.FromSeconds(2));
        var reacquire = lifecycle.AcquireAsync(CancellationToken.None);

        await Task.Delay(50);
        Assert.False(reacquire.IsCompleted);

        continueDisconnect.TrySetResult();
        await stop.WaitAsync(TimeSpan.FromSeconds(2));
        await using var secondLease = await reacquire.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(2, recorder.StartCallCount);
        Assert.Equal(1, recorder.ReleaseCallCount);
    }
}
