using Sprechen.Proto;
using static Sprechen.Speech.Runtime.Tests.Services.PcmSpeechCaptureSegmenterTestSignals;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PcmSpeechCaptureSegmenterTestCollection))]
public sealed class PcmSpeechCaptureSegmenterBufferedCaptureTests
{
    [Fact]
    public void ReadFrom_WhenShortSpeechIsBufferedInsideSilence_DetectsSpeechAtLiveFrameGranularity()
    {
        var options = new PcmSpeechCaptureSegmenterOptions
        {
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
            TailSilence = TimeSpan.FromMilliseconds(40)
        };
        var ring = new InMemorySpeechSampleRing();
        var cursor = ring.OpenCursor(SampleCursorOrigin.Latest);
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 40,
            options);

        ring.WriteSamples(CreateSilenceChunkMs(360));
        ring.WriteSamples(CreatePcmChunk(durationMs: 150, sampleValue: SpeechSampleValue));
        ring.WriteSamples(CreateSilenceChunkMs(200));

        CapturedSpeechAudio? completed = null;
        for (var i = 0; i < 64; i++)
        {
            var before = cursor;
            var update = segmenter.ReadFrom(ring, ref cursor);

            Assert.Null(update.CompletionException);
            completed ??= update.CompletedUtterance;

            if (cursor.SampleIndex == before.SampleIndex || completed is not null)
            {
                break;
            }
        }

        Assert.NotNull(completed);
    }
}
