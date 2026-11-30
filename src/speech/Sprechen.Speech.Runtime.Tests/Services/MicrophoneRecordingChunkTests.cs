using Bunit;
using MicroSharp;
using MicroSharp.Browser;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecordingTests))]
public sealed class MicrophoneRecordingChunkTests : TestContext
{
    [Fact]
    public async Task Chunks_WhenOnChunkInvoked_YieldsBytes()
    {
        ConfigureMicrophoneInterop(JSInterop);

        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartRecordingAsync(20, CancellationToken.None);
        var payload = FullChunk(1);
        var enumerator = recording.Chunks.GetAsyncEnumerator();

        Assert.False(recording.Completion.IsCompleted);
        js.StartedSessions.Single().OnPcmChunk(payload);
        await recording.StopAsync(CancellationToken.None);
        Assert.True(recording.Completion.IsCompleted);

        Assert.True(await enumerator.MoveNextAsync());
        Assert.Equal(payload, enumerator.Current);
        Assert.False(await enumerator.MoveNextAsync());
    }

    [Fact]
    public async Task Chunks_WhenOnErrorInvoked_Throws()
    {
        ConfigureMicrophoneInterop(JSInterop);

        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartRecordingAsync(20, CancellationToken.None);
        await js.StartedSessions.Single().OnCaptureFault("boom");

        var enumerator = recording.Chunks.GetAsyncEnumerator();
        var exception = await Assert.ThrowsAsync<MicrophoneException>(async () =>
        {
            while (await enumerator.MoveNextAsync())
            {
            }
        });

        Assert.Contains("boom", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Chunks_WhenChunkIsNullOrEmpty_DoesNotYieldChunk()
    {
        ConfigureMicrophoneInterop(JSInterop);

        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartRecordingAsync(20, CancellationToken.None);
        var session = js.StartedSessions.Single();
        var payload = FullChunk(2);
        var enumerator = recording.Chunks.GetAsyncEnumerator();

        session.OnPcmChunk(null);
        session.OnPcmChunk(Array.Empty<byte>());
        session.OnPcmChunk(payload);
        await recording.StopAsync(CancellationToken.None);

        Assert.True(await enumerator.MoveNextAsync());
        Assert.Equal(payload, enumerator.Current);
        Assert.False(await enumerator.MoveNextAsync());
    }

    [Fact]
    public async Task Chunks_WhenErrorMessageIsWhitespace_UsesDefaultMessage()
    {
        ConfigureMicrophoneInterop(JSInterop);

        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await using var recording = await recorder.StartRecordingAsync(20, CancellationToken.None);
        await js.StartedSessions.Single().OnCaptureFault("  ");

        var enumerator = recording.Chunks.GetAsyncEnumerator();
        var exception = await Assert.ThrowsAsync<MicrophoneException>(async () =>
        {
            while (await enumerator.MoveNextAsync())
            {
            }
        });

        Assert.Contains("Browser microphone capture failed.", exception.Message, StringComparison.Ordinal);
    }

    private static byte[] FullChunk(byte marker)
    {
        var bytes = new byte[new PcmFormat(16_000, TimeSpan.FromMilliseconds(20)).BytesPerChunk];
        bytes[0] = marker;
        return bytes;
    }
}
