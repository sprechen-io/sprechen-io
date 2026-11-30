namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(AssistantPlaybackCoordinatorTests))]
public sealed class AssistantPlaybackLookbackTests
{
    private readonly AssistantPlaybackCoordinatorTestSetup _playback = new();

    [Fact]
    public async Task ResolveCaptureStartContextAsync_PostPlaybackIdle_DefaultsLookBackCursorToPlaybackSettlePoint()
    {
        // Nach kürzlich beendeter Wiedergabe soll Listening einen Startcursor für den Nachlauf erhalten.
        // Die vor dem Aufruf gepufferten 100 Bytes gehören zur bereits beendeten Wiedergabe.
        // Der Cursor soll dahinter liegen; bei einem noch laufenden Signalton gilt ein früherer Bezugspunkt.
        _playback.Ring.WriteSamples(new byte[100]);

        _playback.SetEarconRecentlyCompleted();
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.Listening);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, result.Context);
        Assert.Equal(new SampleCursor(100), result.PlaybackSettleLookbackCursor);
        Assert.NotEqual(new SampleCursor(0), result.PlaybackSettleLookbackCursor);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_WakeFallbackActivationListening_InheritsBoundedSettleLookBackCursor()
    {
        // ActivationListening soll wie Listening den begrenzten Nachlaufcursor erhalten.
        // Damit kann ein Aufruf ohne eigenen Cursor auch während des Wartens eingegangene Daten nutzen.
        // Bereits vor dem Aufruf gepufferte Wiedergabedaten dürfen nicht erneut gelesen werden.
        _playback.Ring.WriteSamples(new byte[100]);

        _playback.SetEarconRecentlyCompleted();
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.ActivationListening);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, result.Context);
        Assert.Equal(new SampleCursor(100), result.PlaybackSettleLookbackCursor);
        Assert.NotEqual(new SampleCursor(0), result.PlaybackSettleLookbackCursor);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_BargeIn_WhenPlaybackActive_DoesNotDefaultLookBackCursor()
    {
        // Eine Unterbrechungsaufnahme beginnt bei laufender Ausgabe und übernimmt keinen Nachlaufcursor.
        _playback.SetTtsPlayback(isPlaying: true, recentlyCompleted: true);
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.PromptInterruption);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackActive, result.Context);
        Assert.Null(result.PlaybackSettleLookbackCursor);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_PostPlaybackContinuation_DoesNotDefaultLookBackCursor()
    {
        // Fortsetzungsaufnahmen übernehmen diesen Standardcursor für neue Aufnahmen nicht.
        _playback.SetEarconRecentlyCompleted();
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.ListeningContinuation);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation, result.Context);
        Assert.Null(result.PlaybackSettleLookbackCursor);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_CleanListening_DoesNotDefaultLookBackCursor()
    {
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.Listening);

        Assert.Equal(SpeechCaptureStartContext.CleanListening, result.Context);
        Assert.Null(result.PlaybackSettleLookbackCursor);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_ListeningCueStillPlaying_AnchorsLookBackCursorAtSpeechEnd()
    {
        // Eine Antwort kann schon während des Signaltons beginnen. Der Cursor muss deshalb
        // vor diesem Ton liegen, damit die währenddessen eingegangenen Daten verfügbar bleiben.
        _playback.Ring.WriteSamples(new byte[100]); // Daten bis zum Ende der Sprachausgabe

        // Während des Signaltons treffen weitere 200 Bytes ein, die zum Antwortanfang gehören können.
        _playback.StartEarcon(() => _playback.Ring.WriteSamples(new byte[200]));
        _playback.SetEarconRecentlyCompleted();
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.Listening);

        // Cursor 100 lässt die während des Signaltons ergänzten Bytes im lesbaren Bereich.
        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, result.Context);
        Assert.Equal(new SampleCursor(100), result.PlaybackSettleLookbackCursor);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_EarconWaitWithoutSettleLoop_KeepsSpeechEndCursor()
    {
        _playback.Ring.WriteSamples(new byte[100]);

        _playback.StartEarcon(() => _playback.Ring.WriteSamples(new byte[200]));
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.Listening);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, result.Context);
        Assert.Equal(new SampleCursor(100), result.PlaybackSettleLookbackCursor);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_CueRegistersMidSettleLoop_KeepsSpeechEndAnchor()
    {
        // Der Signalton kann erst während des Wartens als aktiv gemeldet werden.
        // Sein späteres Ende darf den bereits gesetzten Cursor nicht nach hinten verschieben.
        _playback.Ring.WriteSamples(new byte[100]); // Daten bis zum Ende der Sprachausgabe

        // Die ersten zwei Abfragen melden Ruhe, die Abfragen 3 bis 7 einen laufenden Signalton.
        // Danach kommen 200 Bytes hinzu. Ein erst dann gesetzter Cursor läge bei 300 und
        // würde diese Daten überspringen; erwartet bleibt die frühere Position 100.
        var earconProbes = 0;
        var cueWindowWritten = false;
        _playback.Earcon.SetupGet(s => s.IsPlaying).Returns(() =>
        {
            earconProbes++;
            if (earconProbes < 3)
            {
                return false;
            }

            if (earconProbes <= 7)
            {
                return true;
            }

            if (!cueWindowWritten)
            {
                cueWindowWritten = true;
                _playback.Ring.WriteSamples(new byte[200]);
            }

            return false;
        });

        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.Listening);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, result.Context);
        Assert.Equal(new SampleCursor(100), result.PlaybackSettleLookbackCursor);
    }
}
