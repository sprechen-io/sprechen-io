using Sprechen.Speech.Runtime.Tests.Services;
using static Sprechen.Speech.Runtime.Tests.Capture.CaptureTerminalTestSetup;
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Drain_PreservesExactBufferedAudioAndCancelsEmptySlot(bool segmentCapture)
    {
        var segmenter = CreateSlotSegmenter();
        var firstChunk = CreatePcmChunk(durationMs: 64, sampleValue: 0x5555);
        var secondChunk = CreatePcmChunk(durationMs: 64, sampleValue: 0x4444);
        segmenter.ProcessChunk(firstChunk);
        segmenter.ProcessChunk(secondChunk);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var captureStore = new ActiveCaptureSlotStore();
        var segmentStore = new ActiveSegmentSlotStore();
        using CaptureSlot slot = segmentCapture
            ? segmentStore.Arm(segmenter)
            : captureStore.Arm(segmenter, SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening));
        Action<CaptureCancellationKind, CancellationToken> cancel = segmentCapture
            ? new ActiveSegmentTerminalSignal(segmentStore).CancelActiveCapture
            : new ActiveCaptureTerminalSignal(captureStore).CancelActiveCapture;

        cancel(CaptureCancellationKind.Drain, cancellation.Token);

        var partial = await slot.CaptureTask.WaitAsync(TerminalWait);
        Assert.Equal(SpeechAudioMimeType.Pcm, partial.MimeType);
        Assert.Collection(partial.Chunks, chunk => Assert.Equal(firstChunk, chunk), chunk => Assert.Equal(secondChunk, chunk));
        Assert.Null(captureStore.Clear());
        Assert.Null(segmentStore.Clear());

        using CaptureSlot empty = segmentCapture ? segmentStore.Arm(CreateSlotSegmenter()) : ArmListeningSlot(captureStore);
        cancel(CaptureCancellationKind.Drain, cancellation.Token);

        var error = await Assert.ThrowsAsync<TaskCanceledException>(() => WaitForSlotTerminalAsync(empty));
        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.Null(captureStore.Clear());
        Assert.Null(segmentStore.Clear());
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
