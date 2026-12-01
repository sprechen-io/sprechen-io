using Bunit;
using Microsoft.JSInterop;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecordingTests))]
public sealed class MicrophoneRecordingStopTests : TestContext
{
    [Fact]
    public async Task StopAsync_WhenStoppedViaCallback_Completes()
    {
        ConfigureMicrophoneInterop(JSInterop);

        await using var recording = await MicrophoneRecordingTestFactory.StartAsync(JSInterop.JSRuntime, timesliceMilliseconds: 20, CancellationToken.None);

        await recording.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StopAsync_WhenJsThrows_PropagatesAndAllowsRetry()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        var disconnect = JSInterop.SetupVoid("micRecorder.disconnect", _ => true);
        disconnect.SetException(new JSException("disconnected"));

        await using var recording = await MicrophoneRecordingTestFactory.StartAsync(JSInterop.JSRuntime, timesliceMilliseconds: 20, CancellationToken.None);

        await Assert.ThrowsAsync<JSException>(() => recording.StopAsync(CancellationToken.None).AsTask());
        disconnect.SetVoidResult();

        await recording.StopAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.disconnect", calledTimes: 2);
    }

    [Fact]
    public async Task StopAsync_WhenCalledTwice_WaitsForStop()
    {
        ConfigureMicrophoneInterop(JSInterop);

        await using var recording = await MicrophoneRecordingTestFactory.StartAsync(JSInterop.JSRuntime, timesliceMilliseconds: 20, CancellationToken.None);

        var firstStop = recording.StopAsync(CancellationToken.None).AsTask();
        var secondStop = recording.StopAsync(CancellationToken.None).AsTask();

        await Task.WhenAll(firstStop, secondStop);
    }

    [Fact]
    public async Task StopAsync_CompletesTheChunkStreamWithoutABrowserCallback()
    {
        ConfigureMicrophoneInterop(JSInterop);

        await using var recording = await MicrophoneRecordingTestFactory.StartAsync(JSInterop.JSRuntime, timesliceMilliseconds: 20, CancellationToken.None);

        await recording.StopAsync(CancellationToken.None);

        var enumerator = recording.Chunks.GetAsyncEnumerator();
        Assert.False(await enumerator.MoveNextAsync());
    }

    [Fact]
    public async Task StopAsync_WhenJsThrowsObjectDisposed_CompletesWithoutThrowing()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        JSInterop.SetupVoid("micRecorder.disconnect", _ => true).SetException(new ObjectDisposedException("js"));

        await using var recording = await MicrophoneRecordingTestFactory.StartAsync(JSInterop.JSRuntime, timesliceMilliseconds: 20, CancellationToken.None);

        await recording.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StopAsync_WhenJsThrowsOperationCanceled_PropagatesAndAllowsRetry()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        var disconnect = JSInterop.SetupVoid("micRecorder.disconnect", _ => true);
        disconnect.SetException(new OperationCanceledException("cancelled"));

        await using var recording = await MicrophoneRecordingTestFactory.StartAsync(JSInterop.JSRuntime, timesliceMilliseconds: 20, CancellationToken.None);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => recording.StopAsync(CancellationToken.None).AsTask());
        disconnect.SetVoidResult();

        await recording.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task DisposeAsync_WhenStopThrowsUnexpectedException_PropagatesAndAllowsRetry()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        var disconnect = JSInterop.SetupVoid("micRecorder.disconnect", _ => true);
        disconnect.SetException(new InvalidOperationException("unexpected"));

        var recording = await MicrophoneRecordingTestFactory.StartAsync(JSInterop.JSRuntime, timesliceMilliseconds: 20, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() => recording.DisposeAsync().AsTask());
        disconnect.SetVoidResult();

        await recording.DisposeAsync();

        JSInterop.VerifyInvoke("micRecorder.disconnect", calledTimes: 2);
    }
}
