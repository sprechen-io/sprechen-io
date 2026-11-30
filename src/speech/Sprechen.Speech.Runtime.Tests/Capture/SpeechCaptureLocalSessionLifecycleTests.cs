using Sprechen.Speech.Runtime.Tests.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Capture.CaptureLifecycleTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class SpeechCaptureLocalSessionLifecycleTests
{
    [Fact]
    public async Task AcquireAsync_ReusesWarmSessionBeforeIdleTimeout_AndStopsAfterTimeout()
    {
        var recorder = new ControlledMicrophoneRecorder();
        await using var lifecycle = CreateLifecycle(recorder, TimeSpan.FromMilliseconds(250));

        await using (await lifecycle.AcquireAsync(CancellationToken.None))
        {
        }

        await Task.Delay(20);
        Assert.Equal(1, recorder.StartCallCount);
        Assert.Equal(0, recorder.StopCallCount);

        await using (await lifecycle.AcquireAsync(CancellationToken.None))
        {
        }

        Assert.Equal(1, recorder.StartCallCount);
        await WaitUntilAsync(() => recorder.StopCallCount == 1, TimeSpan.FromSeconds(5));
        Assert.Equal(1, recorder.RequestAccessCallCount);
    }

    [Fact]
    public async Task PauseAsync_ReleasesMicrophoneSoAnnouncedOffMeansOff()
    {
        var recorder = new ControlledMicrophoneRecorder();
        await using var lifecycle = CreateLifecycle(recorder, TimeSpan.FromSeconds(30));

        await using (await lifecycle.AcquireAsync(CancellationToken.None))
        {
        }

        Assert.Equal(1, recorder.StartCallCount);
        Assert.Equal(0, recorder.ReleaseCallCount);

        await lifecycle.PauseAsync(CancellationToken.None);

        Assert.Equal(1, recorder.ReleaseCallCount);

        await using (await lifecycle.AcquireAsync(CancellationToken.None))
        {
        }

        Assert.Equal(2, recorder.StartCallCount);
    }

    [Fact]
    public async Task StopAsync_ReleasesMicrophoneSoStoppedMeansOff()
    {
        var recorder = new ControlledMicrophoneRecorder();
        await using var lifecycle = CreateLifecycle(recorder, TimeSpan.FromSeconds(30));

        await using (await lifecycle.AcquireAsync(CancellationToken.None))
        {
        }

        Assert.Equal(1, recorder.StartCallCount);
        Assert.Equal(0, recorder.ReleaseCallCount);

        await lifecycle.StopAsync(CancellationToken.None);

        Assert.Equal(1, recorder.ReleaseCallCount);
    }

    [Fact]
    public async Task IdleStop_ReleasesMicrophoneSoStoppedMeansOff()
    {
        var recorder = new ControlledMicrophoneRecorder();
        await using var lifecycle = CreateLifecycle(recorder, TimeSpan.FromMilliseconds(250));

        await using (await lifecycle.AcquireAsync(CancellationToken.None))
        {
        }

        await WaitUntilAsync(() => recorder.ReleaseCallCount == 1, TimeSpan.FromSeconds(5));
        Assert.Equal(1, recorder.StopCallCount);
    }

    [Fact]
    public async Task ReleaseAsync_FromLeaseBeforeStop_DoesNotIdleStopReacquiredGeneration()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var idleTimeout = TimeSpan.FromMilliseconds(100);
        await using var lifecycle = CreateLifecycle(recorder, idleTimeout);
        var firstLease = await lifecycle.AcquireAsync(CancellationToken.None);

        await lifecycle.StopAsync(CancellationToken.None);
        var secondLease = await lifecycle.AcquireAsync(CancellationToken.None);

        await firstLease.DisposeAsync();
        await Task.Delay(idleTimeout + idleTimeout);
        Assert.Equal(1, recorder.ReleaseCallCount);
        Assert.Equal(2, recorder.StartCallCount);

        await secondLease.DisposeAsync();
        await WaitUntilAsync(() => recorder.ReleaseCallCount == 2, TimeSpan.FromSeconds(2));
    }
}
