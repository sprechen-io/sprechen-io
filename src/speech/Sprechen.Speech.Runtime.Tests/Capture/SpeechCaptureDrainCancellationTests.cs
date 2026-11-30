using Sprechen.Speech.Runtime.Tests.Services;
using static Sprechen.Speech.Runtime.Tests.Services.ActiveCaptureCoordinatorTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

/// <summary>
/// Prüft Drain und Abort am Aufnahmekoordinator. Drain gibt nach Sprachbeginn
/// bisher erfasstes Audio zurück; Abort bricht die wartende Aufnahmeaufgabe ab.
/// Der Aufrufer kann dadurch ein ausdrücklich gewünschtes Teilergebnis erhalten.
/// </summary>
public sealed class SpeechCaptureDrainCancellationTests
{
    [Fact]
    public async Task CancelActiveCapture_with_Drain_emits_partial_CapturedSpeechAudio()
    {
        var coordinator = CreateCoordinatorForCancellation(new StubMicGateState(isHardOff: false), out var ring);
        var captureTask = StartListeningCapture(coordinator, CancellationToken.None, silenceDebounceMs: 1_000);

        await FeedSpeechAfterStartupDelayAsync(coordinator, ring);

        coordinator.CancelActiveCapture(CaptureCancellationKind.Drain, CancellationToken.None);

        var captured = await captureTask.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotNull(captured);
        Assert.NotEmpty(captured.Chunks);
        Assert.True(
            captured.Chunks.Sum(c => c.Length) > 0,
            "Drain must emit a non-empty partial CapturedSpeechAudio (TrySetResult), not collapse via TrySetCanceled.");
        Assert.Equal(SpeechAudioMimeType.Pcm, captured.MimeType);
    }

    [Fact]
    public async Task CancelActiveCapture_with_Abort_keeps_TrySetCanceled_behavior()
    {
        var coordinator = CreateCoordinatorForCancellation(new StubMicGateState(isHardOff: false), out var ring);
        var captureTask = StartListeningCapture(coordinator, CancellationToken.None, silenceDebounceMs: 1_000);

        await FeedSpeechAfterStartupDelayAsync(coordinator, ring);

        using var abortCts = new CancellationTokenSource();
        abortCts.Cancel();

        coordinator.CancelActiveCapture(CaptureCancellationKind.Abort, abortCts.Token);

        await Assert.ThrowsAsync<TaskCanceledException>(() => captureTask.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    private static async Task FeedSpeechAfterStartupDelayAsync(
        SpeechCaptureActiveCaptureCoordinator coordinator,
        InMemorySpeechSampleRing ring)
    {
        // Ohne beobachtbares Aktivierungssignal wartet der Test kurz vor der Audiozufuhr.
        // Diese Verzögerung bestätigt den tatsächlichen Aufnahmezustand nicht.
        await Task.Yield();
        for (var i = 0; i < 50; i++)
        {
            await Task.Delay(2);
        }

        // Genügend synthetische Sprache liefern, um einen bestätigten Beginn und gepuffertes Audio zu erhalten.
        for (var i = 0; i < 6; i++)
        {
            await ProcessChunkAsync(coordinator, ring, CreatePcmChunk(durationMs: 64, sampleValue: 0x5555));
        }
    }
}
