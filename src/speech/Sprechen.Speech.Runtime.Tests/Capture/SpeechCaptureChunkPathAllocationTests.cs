using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Speech.App.BrowserInfrastructure.Services;

namespace Sprechen.Speech.Runtime.Tests.Capture;

/// <summary>
/// Misst den ausdrücklich ungebundenen Altpfad über <c>OnChunk</c>. Eine verbundene
/// Paketaufnahme legt diesen Kanal nicht an und wird hier nicht gemessen. Die
/// 664-Byte-Arrays entstehen vor dem Messfenster. Das Budget gilt nur für diesen
/// Altpfad: eine Kopie des 640-Byte-Blocks plus Wachstum der unbegrenzten Kanäle.
/// </summary>
public sealed class SpeechCaptureChunkPathAllocationTests
{
    private const int SampleRateHz = InMemorySpeechSampleRing.SampleRateHz;
    private const int BytesPerSample = InMemorySpeechSampleRing.BytesPerSample;
    private const int ChunkMs = 20;
    private const int LiveFrameBytes = SampleRateHz * BytesPerSample * ChunkMs / 1000;
    private const int MarshalledChunkBytes = 664;
    private const int MeasuredChunks = 2_000;
    private const int WarmupChunks = 64;

    // 32 Bytes je Block erlauben Kanalwachstum und anteilige Pumpenkosten;
    // eine zweite 640-Byte-Kopie überschreitet diesen Spielraum deutlich.
    private const int ChannelGrowthAllowanceBytesPerChunk = 32;

    [Fact]
    public async Task OnChunkThroughPumpAndDispatcher_AllocatesAtMostOneLiveFramePlusChannelGrowth()
    {
        var chunks = new byte[MeasuredChunks + WarmupChunks][];
        for (var i = 0; i < chunks.Length; i++)
        {
            chunks[i] = new byte[MarshalledChunkBytes];
        }

        await using var setup = new LocalCaptureChunkSourceTestSetup(TimeSpan.FromMinutes(10));
        var dispatcher = setup.Dispatcher;
        await using var source = await setup.Factory.CreateAsync(CancellationToken.None);
        using var drainCts = new CancellationTokenSource();
        var drain = DrainAsync(source.Chunks, drainCts.Token);

        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        await RunPathAsync(ring, dispatcher, chunks, offset: 0, count: WarmupChunks);

        var before = GC.GetAllocatedBytesForCurrentThread();
        await RunPathAsync(ring, dispatcher, chunks, offset: WarmupChunks, count: MeasuredChunks);
        var allocatedPerChunk = (GC.GetAllocatedBytesForCurrentThread() - before) / MeasuredChunks;

        drainCts.Cancel();
        try
        {
            await drain;
        }
        catch (OperationCanceledException)
        {
        }

        var bound = LiveFrameBytes + ChannelGrowthAllowanceBytesPerChunk;
        Assert.True(
            allocatedPerChunk < bound,
            $"chunk path allocated ~{allocatedPerChunk} B/chunk; expected < {bound} B (640 B live frame + {ChannelGrowthAllowanceBytesPerChunk} B channel growth).");
    }

    private static async Task RunPathAsync(
        InMemorySpeechSampleRing ring,
        SpeechCaptureChunkDispatcher dispatcher,
        byte[][] chunks,
        int offset,
        int count)
    {
        var recording = ScriptedMicrophoneRecording.Create(static (_, _) => Task.CompletedTask);
        var pump = new SpeechCaptureSessionPump(ring, NullLogger.Instance);
        for (var i = 0; i < count; i++)
        {
            recording.OnChunk(chunks[offset + i]);
        }

        recording.OnStopped();
        await pump.RunAsync(
            recording,
            dispatcher.ProcessChunkAsync,
            static _ => { },
            CancellationToken.None);
    }

    private static async Task DrainAsync(IAsyncEnumerable<byte[]> chunks, CancellationToken cancellationToken)
    {
        await foreach (var _ in chunks.WithCancellation(cancellationToken))
        {
        }
    }
}
