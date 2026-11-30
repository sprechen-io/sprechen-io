using Microsoft.Extensions.Options;

namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Baut Versuchsdurchführung, Blockverarbeitung und Abschlusssignale mit gemeinsamem Zustand auf,
/// damit die beteiligten Aufnahmewege denselben aktiven Versuch verwalten. Der
/// Aufnahmekoordinator beendet die Laufzeit beim Freigeben.
/// </summary>
internal sealed class ActiveCaptureRuntimeGraph
{
    private static readonly TimeSpan DefaultChunkLivenessTimeout =
        new SpeechCaptureClientOptions().ChunkArrivalLivenessTimeout;
    private readonly SpeechSampleRing _sampleRing;

    public ActiveCaptureRuntimeGraph(
        IUserSpeechBargeInHandler bargeInHandler,
        ActiveCaptureTrace trace,
        SpeechCaptureSegmenterFactory segmenterFactory,
        SpeechSampleRing sampleRing,
        IMicGateState micGateState,
        IOptions<SpeechCaptureClientOptions>? captureOptions = null)
    {
        ArgumentNullException.ThrowIfNull(bargeInHandler);
        ArgumentNullException.ThrowIfNull(segmenterFactory);
        ArgumentNullException.ThrowIfNull(micGateState);
        ArgumentNullException.ThrowIfNull(trace);
        _sampleRing = sampleRing ?? throw new ArgumentNullException(nameof(sampleRing));

        var chunkLivenessTimeout = ResolveLivenessTimeout(captureOptions);
        var browserDebugConsole = trace.BrowserDebugConsole;
        var slotStore = new ActiveCaptureSlotStore(sampleRing);
        TerminalSignal = new ActiveCaptureTerminalSignal(slotStore);
        var chunkLiveness = new CaptureChunkLivenessGuard(
            chunkLivenessTimeout,
            browserDebugConsole,
            "capture stalled; no chunk within liveness window");
        var cursorBacklogDrainer = new ActiveCaptureCursorBacklogDrainer(slotStore, browserDebugConsole);
        ChunkFlow = new ActiveCaptureChunkFlow(
            slotStore,
            bargeInHandler,
            trace,
            chunkLiveness);
        var slotArming = new ActiveCaptureSlotArming(segmenterFactory, slotStore, TerminalSignal);
        AttemptFlow = new ActiveCaptureAttemptFlow(
            new ActiveCaptureMicGateGuard(micGateState),
            trace,
            slotArming,
            cursorBacklogDrainer,
            chunkLiveness);
    }

    internal ActiveCaptureAttemptFlow AttemptFlow { get; }

    internal ActiveCaptureChunkFlow ChunkFlow { get; }

    internal ActiveCaptureTerminalSignal TerminalSignal { get; }

    internal SampleCursor OpenLiveCaptureCursor() => _sampleRing.OpenCursor(SampleCursorOrigin.Latest);

    private static TimeSpan ResolveLivenessTimeout(IOptions<SpeechCaptureClientOptions>? captureOptions)
    {
        var configured = captureOptions?.Value.ChunkArrivalLivenessTimeout ?? DefaultChunkLivenessTimeout;
        return configured > TimeSpan.Zero ? configured : DefaultChunkLivenessTimeout;
    }

    internal void Shutdown()
    {
        TerminalSignal.DisposeActiveCapture();
        AttemptFlow.Dispose();
    }
}
