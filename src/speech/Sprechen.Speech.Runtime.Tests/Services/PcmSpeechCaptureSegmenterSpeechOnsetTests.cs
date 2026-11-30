using System.Linq;
using Sprechen.Proto;
using static Sprechen.Speech.Runtime.Tests.Services.PcmSpeechCaptureSegmenterTestSignals;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PcmSpeechCaptureSegmenterTestCollection))]
public sealed class PcmSpeechCaptureSegmenterSpeechOnsetTests
{
    private static readonly PcmSpeechCaptureSegmenterOptions SegmenterOptions = new();

    [Fact]
    public void ProcessChunk_WhenSpeechStartIsConfirmed_SignalsSpeechStartOnce()
    {
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: 3000, SegmenterOptions);

        segmenter.ProcessChunk(CreateSilenceChunkMs(20));

        PcmSpeechCaptureSegmenterUpdate first = default;
        for (var i = 0; i < 6; i++)
        {
            first = segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        }

        Assert.True(first.SpeechStarted);
        Assert.Null(first.CompletedUtterance);
        Assert.Null(first.CompletionException);

        var second = segmenter.ProcessChunk(CreateSpeechChunkMs(20));

        Assert.False(second.SpeechStarted);
        Assert.Null(second.CompletedUtterance);
        Assert.Null(second.CompletionException);
    }

    [Fact]
    public void ProcessChunk_WhenSpeechEndsBeforeConfirmation_ResetsConservesAudioAndWaitsForRealSpeech()
    {
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: 200, SegmenterOptions);

        // Die Referenzen der kurzen Kandidaten aufbewahren, um ihren Erhalt nach dem Zurücksetzen zu prüfen.
        var firstCandidate = CreateSpeechChunkMs(20);
        var secondCandidate = CreateSpeechChunkMs(20);
        var first = segmenter.ProcessChunk(firstCandidate);
        var second = segmenter.ProcessChunk(secondCandidate);

        // Ein stiller Block unterbricht den noch nicht bestätigten Sprachbeginn.
        var reset = segmenter.ProcessChunk(CreateSilenceChunkMs(20));

        Assert.False(first.SpeechStarted);
        Assert.False(second.SpeechStarted);
        Assert.False(reset.SpeechStarted);
        Assert.Null(reset.CompletedUtterance);
        Assert.Null(reset.CompletionException);

        PcmSpeechCaptureSegmenterUpdate confirmed = default;
        for (var i = 0; i < 6; i++)
        {
            confirmed = segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        }

        Assert.True(confirmed.SpeechStarted);
        Assert.Null(confirmed.CompletedUtterance);
        Assert.Null(confirmed.CompletionException);

        PcmSpeechCaptureSegmenterUpdate completed = default;
        for (var i = 0; i < 200; i++)
        {
            completed = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            if (completed.CompletedUtterance is not null)
            {
                break;
            }
        }

        Assert.NotNull(completed.CompletedUtterance);

        Assert.Contains(completed.CompletedUtterance!.Chunks, chunk => ReferenceEquals(chunk, firstCandidate));
        Assert.Contains(completed.CompletedUtterance!.Chunks, chunk => ReferenceEquals(chunk, secondCandidate));
    }

    [Fact]
    public void ProcessChunk_WhenManyFalseStartsOccur_ConservedAudioStaysBoundedByPreRoll()
    {
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: 200, SegmenterOptions);

        // Wiederholte kurze Kandidaten dürfen den gepufferten Vorlauf nicht unbegrenzt wachsen lassen.
        for (var cycle = 0; cycle < 50; cycle++)
        {
            segmenter.ProcessChunk(CreateSpeechChunkMs(20));
            segmenter.ProcessChunk(CreateSpeechChunkMs(20));
            segmenter.ProcessChunk(CreateSilenceChunkMs(20));
        }

        for (var i = 0; i < 10; i++)
        {
            segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        }

        PcmSpeechCaptureSegmenterUpdate completed = default;
        for (var i = 0; i < 200; i++)
        {
            completed = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            if (completed.CompletedUtterance is not null)
            {
                break;
            }
        }

        Assert.NotNull(completed.CompletedUtterance);

        // Die Obergrenze berücksichtigt Vorlauf, zehn Sprachblöcke und den gekürzten Nachlauf.
        Assert.True(
            completed.CompletedUtterance!.Chunks.Count <= SegmenterOptions.MaxPreRollChunks + 10 + 11,
            $"Utterance grew to {completed.CompletedUtterance.Chunks.Count} chunks, beyond the pre-roll-bounded maximum.");
    }

    [Fact]
    public void ProcessChunk_WhenSpeechStarts_DoesNotDuplicateFirstSpeechChunkAndKeepsBufferedPreRoll()
    {
        const int debounceMs = 3000;
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: debounceMs, SegmenterOptions);

        var silenceChunks = new List<byte[]>(capacity: 10);
        for (var i = 0; i < 10; i++)
        {
            var chunk = CreateSilenceChunkMs(20);
            silenceChunks.Add(chunk);
            segmenter.ProcessChunk(chunk);
        }

        var speechChunks = new List<byte[]>(capacity: 10);
        for (var i = 0; i < 10; i++)
        {
            var chunk = CreateSpeechChunkMs(20);
            speechChunks.Add(chunk);
            segmenter.ProcessChunk(chunk);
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

        // Der Vorlauf muss vor den Sprachblöcken stehen, ohne den ersten Sprachblock zu verdoppeln.
        for (var i = 0; i < silenceChunks.Count; i++)
        {
            Assert.Same(silenceChunks[i], chunks[i]);
        }

        Assert.Same(speechChunks[0], chunks[silenceChunks.Count]);
        Assert.Same(speechChunks[1], chunks[silenceChunks.Count + 1]);
    }

    [Fact]
    public void ProcessChunk_WhenSpeechStarts_RetainsAtLeastQuarterSecondOfPreOnsetAudio()
    {
        // Vorlauf erhält auch Audio vor dem Überschreiten der Sprachschwelle, etwa leise Anlaute.
        const int chunkMs = 20;
        const int minLeadInMs = 250;
        const int debounceMs = 3000;
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: debounceMs, SegmenterOptions);

        // Mehr als die geforderte Mindestdauer an Vorlauf bereitstellen.
        const int preOnsetChunks = 20;
        var preOnsetSilence = new List<byte[]>(capacity: preOnsetChunks);
        for (var i = 0; i < preOnsetChunks; i++)
        {
            var chunk = CreateSilenceChunkMs(chunkMs);
            preOnsetSilence.Add(chunk);
            segmenter.ProcessChunk(chunk);
        }

        var firstSpeechChunk = CreateSpeechChunkMs(chunkMs);
        segmenter.ProcessChunk(firstSpeechChunk);
        for (var i = 0; i < 9; i++)
        {
            segmenter.ProcessChunk(CreateSpeechChunkMs(chunkMs));
        }

        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < 150; i++)
        {
            update = segmenter.ProcessChunk(CreateSilenceChunkMs(chunkMs));
            if (update.CompletedUtterance is not null)
            {
                break;
            }
        }

        Assert.NotNull(update.CompletedUtterance);
        var chunks = update.CompletedUtterance!.Chunks;

        var firstSpeechIndex = chunks.ToList().FindIndex(chunk => ReferenceEquals(chunk, firstSpeechChunk));
        Assert.True(firstSpeechIndex >= 0, "The first speech chunk must appear in the completed segment.");

        var leadInMs = firstSpeechIndex * chunkMs;
        Assert.True(
            leadInMs >= minLeadInMs,
            $"Expected at least {minLeadInMs}ms of pre-onset lead-in, but only {leadInMs}ms preceded the first speech chunk.");
    }

    [Fact]
    public void ProcessChunk_WhenSilenceExceedsMaxInitialSilence_CompletesWithNoSpeechDetected()
    {
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: 3000, SegmenterOptions);

        PcmSpeechCaptureSegmenterUpdate update = new(false, null, null);

        for (var i = 0; i < 15; i++)
        {
            update = segmenter.ProcessChunk(CreateSilenceChunkMs(1000));
            if (update.CompletionException is not null)
            {
                break;
            }
        }

        Assert.IsType<NoSpeechDetectedException>(update.CompletionException);
        Assert.Null(update.CompletedUtterance);
    }

    [Fact]
    public void ProcessChunk_WhenOnsetBeginsNearInitialSilenceDeadlineThenDips_DoesNotOrphanUtteranceAsNoSpeech()
    {
        // Ein Kandidat kurz vor Ablauf der Anfangsstille darf durch eine kurze Unterbrechung nicht sofort als NoSpeech enden.
        var options = new PcmSpeechCaptureSegmenterOptions
        {
            MaxInitialSilence = TimeSpan.FromMilliseconds(100),
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(120),
        };
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: 200, options);

        for (var i = 0; i < 4; i++)
        {
            var silence = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            Assert.Null(silence.CompletionException);
        }

        // Der Kandidat hat die Schwelle überschritten, ist aber noch nicht als Sprachbeginn bestätigt.
        var onset = segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        Assert.Null(onset.CompletionException);

        // Die kurze Stille unterbricht den Kandidaten vor seiner Bestätigung.
        var dip = segmenter.ProcessChunk(CreateSilenceChunkMs(20));

        Assert.Null(dip.CompletionException);

        for (var i = 0; i < 6; i++)
        {
            segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        }

        PcmSpeechCaptureSegmenterUpdate completed = default;
        for (var i = 0; i < 200; i++)
        {
            completed = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            if (completed.CompletedUtterance is not null)
            {
                break;
            }

            Assert.Null(completed.CompletionException);
        }

        Assert.NotNull(completed.CompletedUtterance);
    }
}
