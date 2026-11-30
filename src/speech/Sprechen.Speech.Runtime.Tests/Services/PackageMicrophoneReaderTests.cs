using MicroSharp;
using MicroSharp.Browser;
using static Sprechen.Speech.Runtime.Tests.Services.PackageMicrophonePcm;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PackageMicrophoneCaptureIntegrationTests))]
public sealed class PackageMicrophoneReaderTests
{
    [Fact]
    public async Task OnChunkDoesNotSupplyAudioToAnAttachedRecording()
    {
        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartAsync(CancellationToken.None);
        var typed = Assert.IsType<MicrophoneRecording>(recording);
        Assert.Null(typed.GetType().GetMethod("OnChunk"));
        Assert.Null(typed.GetType().GetMethod("OnError"));
        var session = js.StartedSessions.Single();
        session.OnPcmChunk(Array.Empty<byte>());
        var payload = LoudChunk();
        session.OnPcmChunk(payload);

        await using var reader = recording.Chunks.GetAsyncEnumerator();
        Assert.True(await reader.MoveNextAsync());
        Assert.Equal(payload, reader.Current);
        Assert.Equal(MicrophoneSessionState.Running, session.State);
    }

    [Fact]
    public void ProductionRecordingWithoutASessionHasNoInjectionQueue()
    {
        var constructors = typeof(MicrophoneRecording).GetConstructors(
            System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.NonPublic);
        var constructor = Assert.Single(constructors);
        Assert.Equal(typeof(BrowserCaptureLease), constructor.GetParameters().Single().ParameterType);
    }

    [Fact]
    public async Task EarlyBreakAfterOnePackageChunkReleasesTheReaderWithoutStopping()
    {
        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartAsync(CancellationToken.None);
        var session = js.StartedSessions.Single();
        var first = LoudChunk();
        var second = LoudChunk();
        second[0] = 0x11;
        session.OnPcmChunk(first);
        session.OnPcmChunk(second);

        byte[]? observed = null;
        await foreach (var chunk in recording.Chunks)
        {
            observed = chunk;
            break;
        }

        Assert.Equal(first, observed);
        Assert.Equal(MicrophoneSessionState.Running, session.State);
        Assert.DoesNotContain("disconnect", js.Calls);

        await using var again = recording.Chunks.GetAsyncEnumerator();
        Assert.True(await again.MoveNextAsync());
        Assert.Equal(second, again.Current);
    }

    [Fact]
    public async Task CancellingAPendingReadThenDisposingLeavesThePackageSessionRunning()
    {
        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartAsync(CancellationToken.None);
        var session = js.StartedSessions.Single();
        using var cancellation = new CancellationTokenSource();
        var enumerator = recording.Chunks.GetAsyncEnumerator(cancellation.Token);
        var pending = enumerator.MoveNextAsync();
        await Task.Delay(50);
        await cancellation.CancelAsync();

        var canceled = await Record.ExceptionAsync(() => pending.AsTask());
        await enumerator.DisposeAsync();

        Assert.IsAssignableFrom<OperationCanceledException>(canceled);
        Assert.Equal(MicrophoneSessionState.Running, session.State);
        Assert.DoesNotContain("disconnect", js.Calls);
        var payload = LoudChunk();
        session.OnPcmChunk(payload);
        await using var again = recording.Chunks.GetAsyncEnumerator();
        Assert.True(await again.MoveNextAsync());
        Assert.Equal(payload, again.Current);
    }

    [Fact]
    public async Task StoppingWhileTheReaderWaitsCompletesWithoutChannelDisposal()
    {
        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartAsync(CancellationToken.None);
        await using var enumerator = recording.Chunks.GetAsyncEnumerator();
        var pending = enumerator.MoveNextAsync();
        await Task.Delay(50);
        await recorder.StopAsync(CancellationToken.None);
        var moved = await pending.AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(moved);
        Assert.Equal(1, js.Calls.Count(call => call == "disconnect"));
        Assert.DoesNotContain("release", js.Calls);
    }
}
