using Sprechen.Proto;
using static Sprechen.Speech.Runtime.Tests.Services.PcmSpeechCaptureSegmenterTestSignals;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PcmSpeechCaptureSegmenterTestCollection))]
public sealed class PcmSpeechCaptureSegmenterRecentPlaybackTests
{
    [Fact]
    public void ProcessChunk_WhenCaptureStartsAfterRecentPlaybackWithContinuation_DelaysSpeechStartUntilRecentPlaybackGuardExpires()
    {
        var options = new PcmSpeechCaptureSegmenterOptions
        {
            RecentPlaybackSpeechStartGuard = TimeSpan.FromMilliseconds(60)
        };
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3000,
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation,
            options);

        for (var i = 0; i < 3; i++)
        {
            var guarded = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1000));
            Assert.False(guarded.SpeechStarted);
            Assert.Null(guarded.CompletedUtterance);
            Assert.Null(guarded.CompletionException);
        }

        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < 6; i++)
        {
            update = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1000));
        }

        Assert.True(update.SpeechStarted);
        Assert.Null(update.CompletedUtterance);
        Assert.Null(update.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenCaptureStartsAfterRecentPlaybackWithoutContinuation_CalibratesAwayResidualLeakage()
    {
        var options = new PcmSpeechCaptureSegmenterOptions
        {
            RecentPlaybackSpeechStartGuard = TimeSpan.FromMilliseconds(40)
        };
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3000,
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle,
            options);

        var first = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));
        var second = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));
        var third = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));

        Assert.False(first.SpeechStarted);
        Assert.False(second.SpeechStarted);
        Assert.False(third.SpeechStarted);

        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < 6; i++)
        {
            update = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1000));
        }

        Assert.True(update.SpeechStarted);
        Assert.Null(update.CompletedUtterance);
        Assert.Null(update.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenIdlePostPlaybackFloorInflatesFromBleed_QuietShortWordStillConfirmsOnset()
    {
        // Nach hoher Kalibrierungsamplitude muss im Idle-Kontext auch die niedrigere Testamplitude einen Sprachbeginn auslösen können.
        var options = new PcmSpeechCaptureSegmenterOptions
        {
            RecentPlaybackSpeechStartGuard = TimeSpan.FromMilliseconds(40)
        };
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3000,
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle,
            options);

        // Hohe Amplitude während der Schutzzeit und der anschließenden Kalibrierung einspeisen.
        for (var i = 0; i < 4; i++)
        {
            segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 950));
        }

        // Das nur einmal gesetzte SpeechStarted-Signal über alle Prüfblöcke sammeln.
        var speechStarted = false;
        for (var i = 0; i < 12; i++)
        {
            var update = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 800));
            speechStarted |= update.SpeechStarted;
            Assert.Null(update.CompletionException);
        }

        Assert.True(speechStarted);
    }
}
