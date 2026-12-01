using static Sprechen.Speech.Runtime.Tests.Services.PcmSpeechCaptureSegmenterTestSignals;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PcmSpeechCaptureSegmenterTestCollection))]
public sealed class PcmSpeechCaptureOnsetObservationsTests
{
    [Fact]
    public void ProcessChunk_CleanListening_RecordsTheStaticThreshold()
    {
        var segmenter = CreateCleanListeningSegmenter(silenceDebounceMs: 3000, new PcmSpeechCaptureSegmenterOptions
        {
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(40)
        });

        AssertObservations(
            segmenter,
            samples: [200, 350, 300, 400, 450],
            peaks: [200, 350, 350, 400, 450],
            floors: [0, 0, 0, 0, 0],
            thresholds: [350, 350, 350, 350, 350],
            speechStartsOnFrame: 5);
    }

    [Fact]
    public void ProcessChunk_ActivePlayback_RecordsEachDecisionAndRetainsItUntilRetry()
    {
        var segmenter = CreatePlaybackSegmenter(SpeechCaptureStartContext.AssistantPlaybackActive, new PcmSpeechCaptureSegmenterOptions
        {
            ActivePlaybackCalibrationChunkCount = 2,
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(40)
        });

        AssertObservations(
            segmenter,
            samples: [400, 600, 900, 1100, 1400, 1200, 1450, 1420],
            peaks: [400, 600, 900, 1100, 1400, 1400, 1450, 1450],
            floors: [0, 0, 0, 900, 1100, 1100, 1200, 1200],
            thresholds: [0, 0, 0, 1120, 1320, 1320, 1420, 1420],
            speechStartsOnFrame: 8);
    }

    [Fact]
    public void ProcessChunk_ActivePlaybackWithoutCalibration_UsesTheStaticThreshold()
    {
        var segmenter = CreatePlaybackSegmenter(SpeechCaptureStartContext.AssistantPlaybackActive, new PcmSpeechCaptureSegmenterOptions
        {
            ActivePlaybackCalibrationChunkCount = 0,
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(40)
        });

        AssertObservations(
            segmenter,
            samples: [1000, 350],
            peaks: [1000, 1000],
            floors: [0, 0],
            thresholds: [350, 350],
            speechStartsOnFrame: 2);
    }

    [Fact]
    public void ProcessChunk_AfterPlayback_ExcludesGuardedAudioFromTheFloorAndCapsTheThreshold()
    {
        var segmenter = CreatePlaybackSegmenter(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, new PcmSpeechCaptureSegmenterOptions
        {
            RecentPlaybackSpeechStartGuard = TimeSpan.FromMilliseconds(40),
            RecentPlaybackCalibrationChunkCount = 1,
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(40)
        });

        AssertObservations(
            segmenter,
            samples: [1500, 1400, 500, 600, 650, 650],
            peaks: [1500, 1500, 1500, 1500, 1500, 1500],
            floors: [0, 0, 0, 0, 600, 600],
            thresholds: [0, 0, 0, 0, 650, 650],
            speechStartsOnFrame: 6);
    }

    private static void AssertObservations(
        PcmSpeechCaptureSegmenter segmenter,
        short[] samples,
        int[] peaks,
        int[] floors,
        int[] thresholds,
        int speechStartsOnFrame)
    {
        Assert.Equal(samples.Length, peaks.Length);
        Assert.Equal(samples.Length, floors.Length);
        Assert.Equal(samples.Length, thresholds.Length);

        for (var index = 0; index < samples.Length; index++)
        {
            var frame = index + 1;
            var update = ProcessPlaybackChunk(segmenter, samples[index]);
            var observed = segmenter.PeakLevel;

            var expected = (peaks[index], frame, floors[index], thresholds[index], frame == speechStartsOnFrame);
            Assert.Equal(expected, (observed.Observed, observed.ObservedFrames, observed.EstimatedFloor,
                observed.AppliedOnsetThreshold, update.SpeechStarted));
            Assert.Null(update.CompletedUtterance);
            Assert.Null(update.CompletionException);
        }
    }
}
