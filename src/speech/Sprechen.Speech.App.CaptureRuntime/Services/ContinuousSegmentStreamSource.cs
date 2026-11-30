using Microsoft.Extensions.Options;

namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Hält eine gemeinsame Mikrofonsitzung für aufeinanderfolgende Segmente offen,
/// damit die Erfassung mit dem bisherigen Lesecursor fortgesetzt werden kann.
/// </summary>
internal sealed class ContinuousSegmentStreamSource : IContinuousSegmentStreamSource, IAsyncDisposable
{
    private readonly SpeechCaptureLocalSessionLifecycle _localSessionLifecycle;
    private readonly AssistantPlaybackCoordinator _playbackCoordinator;
    private readonly SpeechCaptureSilenceDebounceResolver _silenceDebounceResolver;
    private readonly ActiveSegmentCoordinator _activeSegmentCoordinator;
    private readonly ContinuousSegmentListeningSession _listeningSession;
    private readonly ContinuousSegmentCaptureLifetime _captureLifetime;

    public ContinuousSegmentStreamSource(
        SpeechCaptureLocalSessionLifecycle localSessionLifecycle,
        SpeechCaptureChunkDispatcher chunkDispatcher,
        AssistantPlaybackCoordinator playbackCoordinator,
        SpeechCaptureSilenceDebounceResolver silenceDebounceResolver,
        ActiveSegmentCoordinator activeSegmentCoordinator,
        IOptions<SpeechCaptureClientOptions> captureOptions)
    {
        _localSessionLifecycle = localSessionLifecycle ?? throw new ArgumentNullException(nameof(localSessionLifecycle));
        ArgumentNullException.ThrowIfNull(chunkDispatcher);
        _playbackCoordinator = playbackCoordinator ?? throw new ArgumentNullException(nameof(playbackCoordinator));
        _silenceDebounceResolver = silenceDebounceResolver ?? throw new ArgumentNullException(nameof(silenceDebounceResolver));
        _activeSegmentCoordinator = activeSegmentCoordinator ?? throw new ArgumentNullException(nameof(activeSegmentCoordinator));
        ArgumentNullException.ThrowIfNull(captureOptions);
        _captureLifetime = new ContinuousSegmentCaptureLifetime(captureOptions.Value.ShutdownTimeout);
        _listeningSession = new ContinuousSegmentListeningSession(
            _localSessionLifecycle,
            chunkDispatcher,
            _activeSegmentCoordinator,
            _captureLifetime);
    }

    public async ValueTask BeginListeningAsync(SpeechCaptureMode mode, CancellationToken cancellationToken)
    {
        _captureLifetime.ThrowIfDisposed();

        using var linkedCts = _captureLifetime.LinkCancellation(cancellationToken);

        try
        {
            await _listeningSession.BeginAsync(mode, linkedCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_captureLifetime.IsShuttingDown)
        {
            throw new ObjectDisposedException(nameof(ContinuousSegmentStreamSource));
        }
    }

    public Task<CapturedSpeechAudio> CaptureNextSegmentAsync(CancellationToken cancellationToken)
        => _captureLifetime.TrackCapture(CaptureNextSegmentCoreAsync, cancellationToken);

    private async Task<CapturedSpeechAudio> CaptureNextSegmentCoreAsync(CancellationToken cancellationToken)
    {
        var (mimeType, attemptId) = await _listeningSession
            .PrepareCaptureAttemptAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            var modeBehavior = SpeechCaptureModeBehavior.For(_listeningSession.Mode);
            var silenceDebounceMs = await _silenceDebounceResolver
                .GetSilenceDebounceMsAsync(_listeningSession.Mode, cancellationToken)
                .ConfigureAwait(false);
            // Der Segmentstrom führt seinen eigenen Lesecursor über mehrere Aufnahmen fort.
            // ResetToLiveEdge setzt ihn beim Sitzungsbeginn, beim Stoppen und bei einer Sitzungserneuerung zurück.
            // Deshalb wird hier nur der Startkontext übernommen. Der zusätzliche Lesecursor
            // nach Wiedergabe ist für eine einzelne Aufnahme ohne fortlaufenden Cursor vorgesehen.
            var resolution = await _playbackCoordinator
                .ResolveCaptureStartContextAsync(modeBehavior, cancellationToken)
                .ConfigureAwait(false);

            try
            {
                return await _activeSegmentCoordinator
                    .CaptureNextSegmentAsync(
                        mimeType,
                        silenceDebounceMs,
                        resolution.Context,
                        modeBehavior,
                        cancellationToken,
                        attemptId)
                    .ConfigureAwait(false);
            }
            catch (SpeechCaptureStreamStalledException)
            {
                // Eine Sitzung ohne weitere Audioblöcke vor der Fehlermeldung beenden,
                // damit der nächste Aufnahmeversuch eine neue Sitzung anfordern kann.
                await _localSessionLifecycle.StopAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }
        finally
        {
            _activeSegmentCoordinator.EndCaptureAttempt(attemptId);
        }
    }

    public ValueTask StopListeningAsync(CancellationToken cancellationToken)
        => _listeningSession.StopAsync(cancellationToken);

    public ValueTask DisposeAsync()
        => _captureLifetime.DisposeAsync(DisposeCoreAsync);

    private async Task DisposeCoreAsync()
    {
        var (started, lease) = await _listeningSession.DetachForShutdownAsync().ConfigureAwait(false);
        if (!started)
        {
            return;
        }

        _activeSegmentCoordinator.CancelActiveCapture(CaptureCancellationKind.Abort, CancellationToken.None);
        await _captureLifetime.JoinCaptureFencesAsync().ConfigureAwait(false);

        if (lease is not null)
        {
            await _captureLifetime.AwaitLeaseDisposalAsync(lease.DisposeAsync().AsTask()).ConfigureAwait(false);
        }
    }
}
