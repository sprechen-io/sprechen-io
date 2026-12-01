using Microsoft.Extensions.Options;

namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Fassade der lokalen Spracherfassung: Sitzungslebenszyklus, Abklingen der Wiedergabe
/// und zugelassene Versuche, damit Aufrufer nicht selbst Slot und Mikrofon koppeln.
/// </summary>
internal sealed class SpeechCaptureClient : ISpeechCaptureClient, IModeAwareSpeechCaptureClient, IAsyncDisposable
{
    private readonly AssistantPlaybackCoordinator _playbackCoordinator;
    private readonly SpeechCaptureSilenceDebounceResolver _silenceDebounceResolver;
    private readonly SpeechCaptureLocalSessionLifecycle _localSessionLifecycle;
    private readonly SpeechCaptureActiveCaptureCoordinator _activeCaptureCoordinator;
    private readonly SpeechCaptureRecordingLifetime _recordingLifetime;

    public SpeechCaptureClient(
        AssistantPlaybackCoordinator playbackCoordinator,
        SpeechCaptureSilenceDebounceResolver silenceDebounceResolver,
        SpeechCaptureLocalSessionLifecycle localSessionLifecycle,
        SpeechCaptureActiveCaptureCoordinator activeCaptureCoordinator,
        IOptions<SpeechCaptureClientOptions> captureOptions)
    {
        _playbackCoordinator = playbackCoordinator ?? throw new ArgumentNullException(nameof(playbackCoordinator));
        _silenceDebounceResolver = silenceDebounceResolver ?? throw new ArgumentNullException(nameof(silenceDebounceResolver));
        _localSessionLifecycle = localSessionLifecycle ?? throw new ArgumentNullException(nameof(localSessionLifecycle));
        _activeCaptureCoordinator = activeCaptureCoordinator ?? throw new ArgumentNullException(nameof(activeCaptureCoordinator));
        ArgumentNullException.ThrowIfNull(captureOptions);
        _recordingLifetime = new SpeechCaptureRecordingLifetime(captureOptions.Value.ShutdownTimeout);
    }

    public Task RequestMicrophoneAccessAsync(CancellationToken cancellationToken)
    {
        _recordingLifetime.ThrowIfDisposed();
        return _localSessionLifecycle.RequestMicrophoneAccessAsync(cancellationToken);
    }

    public async Task EnsureCaptureSessionReadyAsync(CancellationToken cancellationToken)
    {
        _recordingLifetime.ThrowIfDisposed();

        await RequestMicrophoneAccessAsync(cancellationToken).ConfigureAwait(false);
        await using var ignored = await _localSessionLifecycle.AcquireAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task StopAsync(CancellationToken cancellationToken) => _localSessionLifecycle.StopAsync(cancellationToken);

    public Task PauseAsync(CancellationToken cancellationToken) => _localSessionLifecycle.PauseAsync(cancellationToken);

    public SampleCursor? SnapshotLiveCaptureCursor()
    {
        _recordingLifetime.ThrowIfDisposed();
        return _activeCaptureCoordinator.OpenLiveCaptureCursor();
    }

    public Task<CapturedSpeechAudio> RecordAsync(CancellationToken cancellationToken)
        => RecordAsync(SpeechCaptureMode.Listening, cancellationToken);

    public Task<CapturedSpeechAudio> RecordAsync(SpeechCaptureMode captureMode, CancellationToken cancellationToken)
        => StartOwnedRecord(captureMode, initialSilenceTimeout: null, startCursor: null, cancellationToken);

    public Task<CapturedSpeechAudio> RecordAsync(
        SpeechCaptureMode captureMode,
        TimeSpan initialSilenceTimeout,
        CancellationToken cancellationToken)
        => StartOwnedRecord(captureMode, initialSilenceTimeout, startCursor: null, cancellationToken);

    public Task<CapturedSpeechAudio> RecordAsync(
        SpeechCaptureMode captureMode,
        TimeSpan initialSilenceTimeout,
        SampleCursor startCursor,
        CancellationToken cancellationToken)
        => StartOwnedRecord(captureMode, initialSilenceTimeout, startCursor, cancellationToken);

    public ValueTask DisposeAsync()
        => _recordingLifetime.DisposeAsync(_localSessionLifecycle);

    private Task<CapturedSpeechAudio> StartOwnedRecord(
        SpeechCaptureMode captureMode,
        TimeSpan? initialSilenceTimeout,
        SampleCursor? startCursor,
        CancellationToken cancellationToken)
        => _recordingLifetime.StartRecord(
            () => RecordAsyncCoreAsync(captureMode, initialSilenceTimeout, startCursor, cancellationToken));

    private async Task<CapturedSpeechAudio> RecordAsyncCoreAsync(
        SpeechCaptureMode captureMode,
        TimeSpan? initialSilenceTimeout,
        SampleCursor? startCursor,
        CancellationToken cancellationToken)
    {
        _recordingLifetime.ThrowIfDisposed();

        var admission = _activeCaptureCoordinator.AdmitCaptureAttempt();
        using var admittedCapture = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            admission.TerminalCancellation);
        var operationToken = admittedCapture.Token;

        try
        {
            await RequestMicrophoneAccessAsync(operationToken).ConfigureAwait(false);
            await using var sessionLease = await _localSessionLifecycle.AcquireAsync(operationToken).ConfigureAwait(false);

            var behavior = SpeechCaptureModeBehavior.For(captureMode);
            var silenceDebounceMs = await _silenceDebounceResolver
                .GetSilenceDebounceMsAsync(captureMode, operationToken)
                .ConfigureAwait(false);
            var resolution = await _playbackCoordinator.ResolveCaptureStartContextAsync(behavior, operationToken)
                .ConfigureAwait(false);

            // Ein expliziter Cursor hat Vorrang. Andernfalls kann der Koordinator nach
            // Wiedergabe einen früheren Cursor liefern, damit Audio aus der Abklingzeit erhalten bleibt.
            var effectiveStartCursor = startCursor ?? resolution.PlaybackSettleLookbackCursor;
            var settings = new CaptureAttemptSettings(
                sessionLease.MimeType,
                silenceDebounceMs,
                resolution.Context,
                behavior,
                initialSilenceTimeout,
                effectiveStartCursor);

            return await _activeCaptureCoordinator
                .CaptureAdmittedAsync(admission, settings, operationToken)
                .ConfigureAwait(false);
        }
        catch (SpeechCaptureStreamStalledException)
        {
            // Ein stehengebliebener Browser-Strom kann lokal noch als erworben gelten.
            // Die Sitzung vor einem erneuten Versuch beenden, damit dieser das Mikrofon neu erwirbt.
            await _localSessionLifecycle.StopAsync(_recordingLifetime.ShutdownToken).ConfigureAwait(false);
            throw;
        }
        catch (OperationCanceledException) when (admission.TerminalCancellation.IsCancellationRequested)
        {
            _activeCaptureCoordinator.ThrowIfCaptureAdmissionInvalid(admission);
            throw;
        }
    }
}
