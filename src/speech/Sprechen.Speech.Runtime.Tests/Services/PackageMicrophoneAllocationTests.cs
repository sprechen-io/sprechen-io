using MicroSharp;
using MicroSharp.Browser;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;
using static Sprechen.Speech.Runtime.Tests.Services.PackageMicrophonePcm;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PackageMicrophoneCaptureIntegrationTests))]
public sealed class PackageMicrophoneAllocationTests
{
    private readonly ITestOutputHelper _output;

    public PackageMicrophoneAllocationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task AttachedPackageReaderMarginalAllocationStaysWithinOnePayloadCopyOfLegacyInjection()
    {
        const int sampleRateHz = 16_000;
        const int bytesPerSample = 2;
        const int chunkMs = 20;
        const int frameBytes = sampleRateHz * bytesPerSample * chunkMs / 1000;
        const int smallCount = 20;
        const int largeCount = 40;
        var chunks = new byte[largeCount][];
        for (var index = 0; index < chunks.Length; index++)
        {
            chunks[index] = LoudChunk();
        }

        var legacyPerChunk = await MeasureLegacyMarginalAsync(chunks, smallCount, largeCount);
        var attachedPerChunk = await MeasureAttachedMarginalAsync(chunks, smallCount, largeCount);
        var ceiling = legacyPerChunk + frameBytes + 512;
        _output.WriteLine(
            $"legacyPerChunk={legacyPerChunk} attachedPerChunk={attachedPerChunk} frameBytes={frameBytes} ceiling={ceiling}");
        Assert.True(
            attachedPerChunk > frameBytes / 2,
            $"attached path allocated ~{attachedPerChunk} B/chunk; the package copy is missing from the window.");
        Assert.True(
            attachedPerChunk < ceiling,
            $"attached path allocated ~{attachedPerChunk} B/chunk; legacy ~{legacyPerChunk} B/chunk; ceiling {ceiling} allows one {frameBytes}-byte package copy plus 512 B object overhead.");
    }

    private static async Task<long> MeasureLegacyMarginalAsync(byte[][] chunks, int smallCount, int largeCount)
    {
        await MeasureLegacyAsync(chunks, largeCount);
        await MeasureLegacyAsync(chunks, smallCount);
        await MeasureLegacyAsync(chunks, largeCount);
        var small = await MeasureLegacyAsync(chunks, smallCount);
        var large = await MeasureLegacyAsync(chunks, largeCount);
        return (large - small) / (largeCount - smallCount);
    }

    private static async Task<long> MeasureLegacyAsync(byte[][] chunks, int count)
    {
        var ring = new InMemorySpeechSampleRing(5_000);
        var pump = new SpeechCaptureSessionPump(ring, NullLogger.Instance);
        await using var recording = ScriptedMicrophoneRecording.Create(static (candidate, _) =>
        {
            candidate.OnStopped();
            return Task.CompletedTask;
        });
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < count; index++)
        {
            recording.OnChunk(chunks[index]);
        }

        await recording.StopAsync();
        await pump.RunAsync(
            recording,
            static (_, _) => Task.CompletedTask,
            static _ => { },
            CancellationToken.None);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private static async Task<long> MeasureAttachedMarginalAsync(byte[][] chunks, int smallCount, int largeCount)
    {
        var js = new PackageMicrophoneJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(js);
        await MeasureAttachedAsync(recorder, js, chunks, largeCount);
        await MeasureAttachedAsync(recorder, js, chunks, smallCount);
        await MeasureAttachedAsync(recorder, js, chunks, largeCount);
        var small = await MeasureAttachedAsync(recorder, js, chunks, smallCount);
        var large = await MeasureAttachedAsync(recorder, js, chunks, largeCount);
        return (large - small) / (largeCount - smallCount);
    }

    private static async Task<long> MeasureAttachedAsync(
        MicrophoneRecorder recorder,
        PackageMicrophoneJsRuntime js,
        byte[][] chunks,
        int count)
    {
        var ring = new InMemorySpeechSampleRing(5_000);
        var pump = new SpeechCaptureSessionPump(ring, NullLogger.Instance);
        await using var recording = await recorder.StartAsync(CancellationToken.None);
        var session = js.StartedSessions[^1];
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < count; index++)
        {
            session.OnPcmChunk(chunks[index]);
        }

        await recorder.StopAsync(CancellationToken.None);
        await pump.RunAsync(
            recording,
            static (_, _) => Task.CompletedTask,
            static _ => { },
            CancellationToken.None);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
