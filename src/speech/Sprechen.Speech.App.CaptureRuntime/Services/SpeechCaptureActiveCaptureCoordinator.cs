namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Verbindet Aufnahmeaufrufe, Pegelauflösung und eintreffende Blöcke mit einem Laufzeitzustand,
/// damit alle Zugänge denselben aktiven Versuch und dessen Abschluss verwenden.
/// </summary>
internal sealed class SpeechCaptureActiveCaptureCoordinator : ISpeechCaptureChunkConsumer, IDisposable
{
    private readonly ActiveCaptureRuntimeGraph _runtimeGraph;
    private readonly SpeechCaptureSpeechAmplitudeThresholdResolver _speechAmplitudeThresholdResolver;

    public SpeechCaptureActiveCaptureCoordinator(
        ActiveCaptureRuntimeGraph runtimeGraph,
        SpeechCaptureSpeechAmplitudeThresholdResolver? speechAmplitudeThresholdResolver = null)
    {
        _runtimeGraph = runtimeGraph ?? throw new ArgumentNullException(nameof(runtimeGraph));
        _speechAmplitudeThresholdResolver = speechAmplitudeThresholdResolver
            ?? new SpeechCaptureSpeechAmplitudeThresholdResolver();
    }

    public SampleCursor OpenLiveCaptureCursor() => _runtimeGraph.OpenLiveCaptureCursor();

    public Task<CapturedSpeechAudio> CaptureAsync(
        SpeechAudioMimeType mimeType,
        int silenceDebounceMs,
        SpeechCaptureStartContext captureStartContext,
        SpeechCaptureModeBehavior behavior,
        TimeSpan? initialSilenceTimeout,
        CancellationToken cancellationToken)
        => CaptureAsync(
            mimeType,
            silenceDebounceMs,
            captureStartContext,
            behavior,
            initialSilenceTimeout,
            startCursor: null,
            cancellationToken);

    public Task<CapturedSpeechAudio> CaptureAsync(
        SpeechAudioMimeType mimeType,
        int silenceDebounceMs,
        SpeechCaptureStartContext captureStartContext,
        SpeechCaptureModeBehavior behavior,
        TimeSpan? initialSilenceTimeout,
        SampleCursor? startCursor,
        CancellationToken cancellationToken)
    {
        var admission = AdmitCaptureAttempt();
        return CaptureAdmittedAsync(
            admission,
            new CaptureAttemptSettings(mimeType, silenceDebounceMs, captureStartContext, behavior, initialSilenceTimeout, startCursor),
            cancellationToken);
    }

    internal CaptureAttemptAdmission AdmitCaptureAttempt() => _runtimeGraph.AttemptFlow.AdmitAttempt();

    internal void ThrowIfCaptureAdmissionInvalid(CaptureAttemptAdmission admission) =>
        _runtimeGraph.AttemptFlow.ThrowIfAdmissionInvalid(admission);

    internal async Task<CapturedSpeechAudio> CaptureAdmittedAsync(
        CaptureAttemptAdmission admission,
        CaptureAttemptSettings settings,
        CancellationToken cancellationToken)
    {
        var speechAmplitudeThreshold = await _speechAmplitudeThresholdResolver
            .GetSpeechAmplitudeThresholdAsync(cancellationToken)
            .ConfigureAwait(false);

        return await _runtimeGraph.AttemptFlow.CaptureAsync(
            new AdmittedCaptureAttempt(admission, speechAmplitudeThreshold),
            settings,
            cancellationToken)
            .ConfigureAwait(false);
    }

    public Task ProcessChunkAsync(byte[] chunk, CancellationToken cancellationToken)
        => _runtimeGraph.ChunkFlow.ProcessChunkAsync(chunk, cancellationToken);

    public void FailActiveCapture(Exception ex)
    {
        _runtimeGraph.TerminalSignal.FailActiveCapture(ex);
    }

    public void CancelActiveCapture(CaptureCancellationKind kind, CancellationToken cancellationToken)
    {
        _runtimeGraph.TerminalSignal.CancelActiveCapture(kind, cancellationToken);
    }

    public void Dispose()
    {
        _runtimeGraph.Shutdown();
    }
}
