using static Sprechen.Speech.Runtime.Tests.Services.PcmSpeechCaptureSegmenterTestSignals;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PcmSpeechCaptureSegmenterTestCollection))]
public sealed class PcmSpeechCaptureSegmenterRecentPlaybackTests
{
    [Fact]
    public void ProcessChunk_WhenCaptureStartsAfterRecentPlaybackWithContinuation_DelaysSpeechStartUntilRecentPlaybackGuardExpires()
    {
        var segmenter = CreateRecentPlaybackSegmenter(
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation,
            guardMs: 60);

        for (var i = 0; i < 3; i++)
        {
            var guarded = ProcessPlaybackChunk(segmenter, sampleValue: 1000);
            Assert.False(guarded.SpeechStarted);
            Assert.Null(guarded.CompletedUtterance);
            Assert.Null(guarded.CompletionException);
        }

        var update = ProcessPlaybackChunks(segmenter, count: 6, sampleValue: 1000);

        Assert.True(update.SpeechStarted);
        Assert.Null(update.CompletedUtterance);
        Assert.Null(update.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenCaptureStartsAfterRecentPlaybackWithoutContinuation_CalibratesAwayResidualLeakage()
    {
        var segmenter = CreateRecentPlaybackSegmenter(
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle,
            guardMs: 40);

        var first = ProcessPlaybackChunk(segmenter, sampleValue: 600);
        var second = ProcessPlaybackChunk(segmenter, sampleValue: 600);
        var third = ProcessPlaybackChunk(segmenter, sampleValue: 600);

        Assert.False(first.SpeechStarted);
        Assert.False(second.SpeechStarted);
        Assert.False(third.SpeechStarted);

        var update = ProcessPlaybackChunks(segmenter, count: 6, sampleValue: 1000);

        Assert.True(update.SpeechStarted);
        Assert.Null(update.CompletedUtterance);
        Assert.Null(update.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenIdlePostPlaybackFloorInflatesFromBleed_QuietShortWordStillConfirmsOnset()
    {
        // Nach hoher Kalibrierungsamplitude muss im Idle-Kontext auch die niedrigere Testamplitude einen Sprachbeginn auslösen können.
        var segmenter = CreateRecentPlaybackSegmenter(
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle,
            guardMs: 40);

        // Hohe Amplitude während der Schutzzeit und der anschließenden Kalibrierung einspeisen.
        ProcessPlaybackChunks(segmenter, count: 4, sampleValue: 950);

        // Das nur einmal gesetzte SpeechStarted-Signal über alle Prüfblöcke sammeln.
        var speechStarted = false;
        for (var i = 0; i < 12; i++)
        {
            var update = ProcessPlaybackChunk(segmenter, sampleValue: 800);
            speechStarted |= update.SpeechStarted;
            Assert.Null(update.CompletionException);
        }

        Assert.True(speechStarted);
    }

    private static PcmSpeechCaptureSegmenter CreateRecentPlaybackSegmenter(
        SpeechCaptureStartContext startContext,
        int guardMs)
        => CreatePlaybackSegmenter(
            startContext,
            new PcmSpeechCaptureSegmenterOptions
            {
                RecentPlaybackSpeechStartGuard = TimeSpan.FromMilliseconds(guardMs)
            });
}
