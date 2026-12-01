using System.Buffers.Binary;
using Microsoft.Extensions.Options;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Capture;

internal sealed class ActiveSegmentCoordinatorTestSetup : IDisposable
{
    private const int ChunkDurationMs = 20;
    private readonly InMemorySpeechSampleRing _ring;

    public ActiveSegmentCoordinatorTestSetup(TimeSpan livenessTimeout, IBrowserDebugConsole? browserDebugConsole = null)
    {
        var optionsFactory = new SpeechCaptureSegmenterOptionsFactory(
            Options.Create(new SpeechCaptureClientOptions()),
            Options.Create(new PcmSpeechCaptureSegmenterOptions
            {
                SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
                TailSilence = TimeSpan.FromMilliseconds(20),
                MaxInitialSilence = TimeSpan.FromSeconds(30),
            }));
        var factory = new SpeechCaptureSegmenterFactory(optionsFactory);
        _ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        Coordinator = new ActiveSegmentCoordinator(
            factory,
            _ring,
            browserDebugConsole ?? new NoOpBrowserDebugConsole(),
            Options.Create(new SpeechCaptureClientOptions { ChunkArrivalLivenessTimeout = livenessTimeout }));
    }

    public ActiveSegmentCoordinator Coordinator { get; }

    public Task<CapturedSpeechAudio> StartCapture() =>
        Coordinator.CaptureNextSegmentAsync(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 20,
            SpeechCaptureStartContext.CleanListening,
            SpeechCaptureModeBehavior.For(SpeechCaptureMode.ActivationListening),
            CancellationToken.None);

    public async Task ProcessChunksAsync(int count, short sampleValue)
    {
        for (var i = 0; i < count; i++)
        {
            var chunk = CreatePcmChunk(sampleValue);
            _ring.WriteSamples(chunk);
            await Coordinator.ProcessChunkAsync(chunk, CancellationToken.None);
        }
    }

    public void Dispose() => Coordinator.Dispose();

    private static byte[] CreatePcmChunk(short sampleValue)
    {
        const int bytesPerSample = InMemorySpeechSampleRing.BytesPerSample;
        var bytes = new byte[ChunkDurationMs * InMemorySpeechSampleRing.SampleRateHz * bytesPerSample / 1000];
        for (var i = 0; i < bytes.Length; i += bytesPerSample)
        {
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i, bytesPerSample), sampleValue);
        }

        return bytes;
    }
}
