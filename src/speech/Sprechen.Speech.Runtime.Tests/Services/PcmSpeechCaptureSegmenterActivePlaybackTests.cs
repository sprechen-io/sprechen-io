using System.Linq;
using Sprechen.Proto;
using static Sprechen.Speech.Runtime.Tests.Services.PcmSpeechCaptureSegmenterTestSignals;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PcmSpeechCaptureSegmenterTestCollection))]
public sealed class PcmSpeechCaptureSegmenterActivePlaybackTests
{
    private static readonly PcmSpeechCaptureSegmenterOptions SegmenterOptions = new();

    [Fact]
    public void ProcessChunk_WhenCaptureStartsDuringPlayback_DoesNotTreatPromptLeakageAsSpeech()
    {
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3000,
            SpeechCaptureStartContext.AssistantPlaybackActive,
            SegmenterOptions);

        var first = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));
        var second = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));
        var third = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));

        Assert.False(first.SpeechStarted);
        Assert.False(second.SpeechStarted);
        Assert.False(third.SpeechStarted);
        Assert.Null(first.CompletedUtterance);
        Assert.Null(second.CompletedUtterance);
        Assert.Null(third.CompletedUtterance);
        Assert.Null(first.CompletionException);
        Assert.Null(second.CompletionException);
        Assert.Null(third.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenCaptureStartsDuringPlayback_TriggersOnSpeechAboveLeakageFloor()
    {
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3000,
            SpeechCaptureStartContext.AssistantPlaybackActive,
            SegmenterOptions);

        for (var i = 0; i < SegmenterOptions.ActivePlaybackCalibrationChunkCount; i++)
        {
            segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));
        }

        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < 6; i++)
        {
            update = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1400));
        }

        Assert.True(update.SpeechStarted);
        Assert.Null(update.CompletedUtterance);
        Assert.Null(update.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenCaptureStartsDuringPlayback_DoesNotConfirmSpeechFromSingleLeakageSpike()
    {
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3000,
            SpeechCaptureStartContext.AssistantPlaybackActive,
            SegmenterOptions);

        PcmSpeechCaptureSegmenterUpdate first = default;
        PcmSpeechCaptureSegmenterUpdate second = default;
        for (var i = 0; i < SegmenterOptions.ActivePlaybackCalibrationChunkCount; i++)
        {
            var update = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));
            if (i == 0)
            {
                first = update;
            }

            if (i == 1)
            {
                second = update;
            }
        }

        var spike = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1100));
        var fourth = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));
        var fifth = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));

        Assert.False(first.SpeechStarted);
        Assert.False(second.SpeechStarted);
        Assert.False(spike.SpeechStarted);
        Assert.False(fourth.SpeechStarted);
        Assert.False(fifth.SpeechStarted);
        Assert.Null(spike.CompletedUtterance);
        Assert.Null(fourth.CompletedUtterance);
        Assert.Null(fifth.CompletedUtterance);
        Assert.Null(spike.CompletionException);
        Assert.Null(fourth.CompletionException);
        Assert.Null(fifth.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenCaptureStartsDuringPlayback_IdleFloorCapDoesNotLowerBargeInThreshold()
    {
        // Bei aktiver Wiedergabe darf dieselbe Begrenzung wie im Idle-Kontext keinen zu frühen Sprachbeginn auslösen.
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3000,
            SpeechCaptureStartContext.AssistantPlaybackActive,
            SegmenterOptions);

        for (var i = 0; i < SegmenterOptions.ActivePlaybackCalibrationChunkCount; i++)
        {
            segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 600));
        }

        var speechStarted = false;
        for (var i = 0; i < 12; i++)
        {
            var update = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 700));
            speechStarted |= update.SpeechStarted;
            Assert.Null(update.CompletionException);
        }

        Assert.False(speechStarted);
    }

    [Fact]
    public void ProcessChunk_WhenCaptureStartsDuringPlayback_UsesExtendedCalibrationWindowForRisingPromptLeakage()
    {
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3000,
            SpeechCaptureStartContext.AssistantPlaybackActive,
            SegmenterOptions);

        for (var i = 0; i < SegmenterOptions.ActivePlaybackCalibrationChunkCount; i++)
        {
            var sampleValue = (short)(500 + (i * 100));
            var update = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: sampleValue));
            Assert.False(update.SpeechStarted);
            Assert.Null(update.CompletedUtterance);
            Assert.Null(update.CompletionException);
        }

        var followUp = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1200));

        Assert.False(followUp.SpeechStarted);
        Assert.Null(followUp.CompletedUtterance);
        Assert.Null(followUp.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenCaptureStartsDuringPlayback_CalibratesAgainstLoudPromptLeakage()
    {
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: 3000,
            SpeechCaptureStartContext.AssistantPlaybackActive,
            SegmenterOptions);

        var first = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1200));
        var second = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1200));
        var third = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1200));

        Assert.False(first.SpeechStarted);
        Assert.False(second.SpeechStarted);
        Assert.False(third.SpeechStarted);
        Assert.Null(first.CompletedUtterance);
        Assert.Null(second.CompletedUtterance);
        Assert.Null(third.CompletedUtterance);
        Assert.Null(first.CompletionException);
        Assert.Null(second.CompletionException);
        Assert.Null(third.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenCaptureStartsDuringPlayback_DoesNotIncludePromptPreRollInCompletedUtterance()
    {
        const int debounceMs = 3000;
        var segmenter = new PcmSpeechCaptureSegmenter(
            SpeechAudioMimeType.Pcm,
            silenceDebounceMs: debounceMs,
            SpeechCaptureStartContext.AssistantPlaybackActive,
            SegmenterOptions);

        var promptChunks = Enumerable.Range(0, SegmenterOptions.ActivePlaybackCalibrationChunkCount)
            .Select(_ => CreatePcmChunk(durationMs: 20, sampleValue: 600))
            .ToArray();
        var speechChunkA = CreatePcmChunk(durationMs: 20, sampleValue: 1400);
        var speechChunkB = CreatePcmChunk(durationMs: 20, sampleValue: 1400);

        foreach (var promptChunk in promptChunks)
        {
            segmenter.ProcessChunk(promptChunk);
        }

        segmenter.ProcessChunk(speechChunkA);
        segmenter.ProcessChunk(speechChunkB);
        for (var i = 0; i < 4; i++)
        {
            segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1400));
        }

        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < 150; i++)
        {
            update = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            if (update.CompletedUtterance is not null)
            {
                break;
            }
        }

        Assert.NotNull(update.CompletedUtterance);

        var chunks = update.CompletedUtterance!.Chunks;
        Assert.Same(speechChunkA, chunks[0]);
        foreach (var promptChunk in promptChunks)
        {
            Assert.DoesNotContain(promptChunk, chunks);
        }
    }
}
