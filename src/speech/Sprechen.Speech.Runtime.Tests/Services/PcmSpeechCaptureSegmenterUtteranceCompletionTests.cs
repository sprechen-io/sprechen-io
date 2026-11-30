using System.Buffers.Binary;
using Sprechen.Proto;
using static Sprechen.Speech.Runtime.Tests.Services.PcmSpeechCaptureSegmenterTestSignals;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(PcmSpeechCaptureSegmenterTestCollection))]
public sealed class PcmSpeechCaptureSegmenterUtteranceCompletionTests
{
    private static readonly PcmSpeechCaptureSegmenterOptions SegmenterOptions = new();

    [Fact]
    public void ProcessChunk_WhenPauseInterruptsSpeech_MaxUtteranceBudgetCountsSpeechOnly()
    {
        var options = new PcmSpeechCaptureSegmenterOptions
        {
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
            TailSilence = TimeSpan.FromMilliseconds(20),
            MaxUtteranceDuration = TimeSpan.FromMilliseconds(100),
            MaxTotalSegmentDuration = TimeSpan.FromSeconds(5),
            MaxInitialSilence = TimeSpan.FromSeconds(30),
        };
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: 200, options);

        // Unterschiedliche Amplituden machen den zweiten Sprachabschnitt im Ergebnis erkennbar.
        for (var i = 0; i < 3; i++)
        {
            segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1000));
        }

        // Die Pause darf das Sprachzeitbudget nicht verbrauchen; ihr Ende liegt vor der Stillegrenze.
        for (var i = 0; i < 5; i++)
        {
            var pauseUpdate = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            Assert.Null(pauseUpdate.CompletedUtterance);
        }

        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < 5; i++)
        {
            update = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1500));
            if (update.CompletedUtterance is not null)
            {
                break;
            }
        }

        Assert.NotNull(update.CompletedUtterance);
        Assert.Contains(
            update.CompletedUtterance!.Chunks,
            chunk => BinaryPrimitives.ReadInt16LittleEndian(chunk.AsSpan(0, BytesPerSample)) == 1500);
    }

    [Fact]
    public void ProcessChunk_WhenAmplitudeAlternates_ClosesAtTotalSegmentCapNotSpeechBudget()
    {
        var options = new PcmSpeechCaptureSegmenterOptions
        {
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
            TailSilence = TimeSpan.FromMilliseconds(20),
            MaxUtteranceDuration = TimeSpan.FromSeconds(5),
            MaxTotalSegmentDuration = TimeSpan.FromMilliseconds(400),
            MaxInitialSilence = TimeSpan.FromSeconds(30),
        };
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: 200, options);

        for (var i = 0; i < 3; i++)
        {
            segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1000));
        }

        // Kurze Pausen verhindern den Stilleabschluss; hier soll die Grenze für die Gesamtdauer greifen.
        PcmSpeechCaptureSegmenterUpdate update = default;
        var cycles = 0;
        for (; cycles < 200; cycles++)
        {
            segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            update = segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue: 1000));
            if (update.CompletedUtterance is not null)
            {
                break;
            }
        }

        Assert.NotNull(update.CompletedUtterance);
        Assert.True(cycles < 30, $"Expected closure near the 400ms total cap, but ran {cycles} cycles.");
    }

    [Fact]
    public void ProcessChunk_WhenSpeechEndsAndSilenceExceedsDebounce_CompletesWithTrimmedTail()
    {
        const int debounceMs = 3000;
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: debounceMs, SegmenterOptions);

        for (var i = 0; i < 10; i++)
        {
            segmenter.ProcessChunk(CreateSilenceChunkMs(20));
        }

        for (var i = 0; i < 10; i++)
        {
            segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        }

        var completed = false;
        var lastUpdate = default(PcmSpeechCaptureSegmenterUpdate);

        for (var i = 0; i < 150; i++)
        {
            lastUpdate = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            if (lastUpdate.CompletedUtterance is not null)
            {
                completed = true;
                break;
            }
        }

        Assert.True(completed);
        Assert.NotNull(lastUpdate.CompletedUtterance);
        Assert.Null(lastUpdate.CompletionException);

        // Erwartet werden zehn Vorlauf-, zehn Sprach- und 25 Nachlaufblöcke.
        Assert.Equal(45, lastUpdate.CompletedUtterance!.Chunks.Count);
    }

    [Fact]
    public void ProcessChunk_WhenTrailingConsonantDecaysBelowThreshold_RetainsItPastTheOldTailCap()
    {
        // Auch unterhalb der Sprachschwelle sollen Daten im Nachlauf erhalten bleiben.
        const int debounceMs = 3000;
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: debounceMs, SegmenterOptions);

        for (var i = 0; i < 10; i++)
        {
            segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        }

        // Den Prüfblock nach 280 ms Stille platzieren.
        for (var i = 0; i < 14; i++)
        {
            segmenter.ProcessChunk(CreateSilenceChunkMs(20));
        }

        // Der zusätzliche stille Block dient als per Referenz identifizierbarer Marker im Nachlauf.
        var trailingConsonant = CreateSilenceChunkMs(20);
        segmenter.ProcessChunk(trailingConsonant);

        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < 200; i++)
        {
            update = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            if (update.CompletedUtterance is not null)
            {
                break;
            }
        }

        Assert.NotNull(update.CompletedUtterance);
        Assert.Contains(
            update.CompletedUtterance!.Chunks,
            chunk => ReferenceEquals(chunk, trailingConsonant));
    }

    [Fact]
    public void ProcessChunk_WhenWakePhaseDebounceBridgesInterWordPause_KeepsWakeWordAndCommandInOneSegment()
    {
        // Zwei Signalabschnitte modellieren Aktivierungswort und Befehl mit einer Pause dazwischen.
        const int wakeDebounceMs = 900;
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: wakeDebounceMs, SegmenterOptions);

        for (var i = 0; i < 10; i++)
        {
            segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        }

        // Die 600-ms-Pause liegt unter der hier gesetzten Stillegrenze von 900 ms.
        for (var i = 0; i < 30; i++)
        {
            var pauseUpdate = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            Assert.Null(pauseUpdate.CompletedUtterance);
            Assert.Null(pauseUpdate.CompletionException);
        }

        for (var i = 0; i < 10; i++)
        {
            var commandUpdate = segmenter.ProcessChunk(CreateSpeechChunkMs(20));
            Assert.Null(commandUpdate.CompletedUtterance);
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
        Assert.Null(update.CompletionException);

        // Der Umfang muss über einen einzelnen Sprachabschnitt samt Nachlauf hinausgehen.
        Assert.True(update.CompletedUtterance!.Chunks.Count > 40);
    }

    [Fact]
    public void ProcessChunk_WhenPauseExceedsWakePhaseDebounce_CompletesBeforeCommand()
    {
        // Eine Pause über der Stillegrenze muss das Segment abschließen.
        const int wakeDebounceMs = 900;
        var segmenter = new PcmSpeechCaptureSegmenter(SpeechAudioMimeType.Pcm, silenceDebounceMs: wakeDebounceMs, SegmenterOptions);

        for (var i = 0; i < 10; i++)
        {
            segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        }

        PcmSpeechCaptureSegmenterUpdate update = default;
        var completedDuringPause = false;
        for (var i = 0; i < 60; i++)
        {
            update = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            if (update.CompletedUtterance is not null)
            {
                completedDuringPause = true;
                break;
            }
        }

        Assert.True(completedDuringPause);
        Assert.NotNull(update.CompletedUtterance);
    }
}
