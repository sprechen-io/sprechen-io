namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Verwaltet den Segmentierer, den Abschluss und die Abbruchregistrierung einer aktiven Aufnahme.
/// </summary>
internal abstract class CaptureSlot : IArmedCaptureWindow
{
    private readonly TaskCompletionSource<CapturedSpeechAudio> _capture = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly PcmSpeechCaptureSegmenter _segmenter;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _cancellationRegistered;

    protected CaptureSlot(PcmSpeechCaptureSegmenter segmenter)
    {
        _segmenter = segmenter ?? throw new ArgumentNullException(nameof(segmenter));
    }

    internal Task<CapturedSpeechAudio> CaptureTask => _capture.Task;

    /// <summary>Höchste pro Frame beobachtete Mittelamplitude für den Aufnahmebericht.</summary>
    public int MaxAmplitudeObserved => _segmenter.PeakLevel.Observed;

    public int ObservedFrameCount => _segmenter.PeakLevel.ObservedFrames;

    /// <summary>Zuletzt geschätzter Hintergrundpegel für die Erkennung des Sprachbeginns.</summary>
    public int EstimatedFloor => _segmenter.PeakLevel.EstimatedFloor;

    /// <summary>Zuletzt verwendete Schwelle zur Erkennung des Sprachbeginns.</summary>
    public int AppliedOnsetThreshold => _segmenter.PeakLevel.AppliedOnsetThreshold;

    protected static void RegisterCancellation<TSlot>(
        CancellationToken cancellationToken,
        TSlot slot,
        Action<TSlot, CancellationToken> cancelSlot,
        string duplicateRegistrationMessage)
        where TSlot : CaptureSlot
    {
        ArgumentNullException.ThrowIfNull(cancelSlot);

        if (slot._cancellationRegistered)
        {
            throw new InvalidOperationException(duplicateRegistrationMessage);
        }

        // Register kann den Callback bei einem bereits abgebrochenen Token direkt aufrufen.
        slot._cancellationRegistered = true;
        slot._cancellationRegistration = cancellationToken.Register(() => cancelSlot(slot, cancellationToken));
    }

    internal PcmSpeechCaptureSegmenterUpdate ReadFrom(SpeechSampleRing sampleRing, ref SampleCursor cursor)
    {
        return _segmenter.ReadFrom(sampleRing, ref cursor);
    }

    internal CapturedSpeechAudio? FlushPartial()
    {
        return _segmenter.FlushPartial();
    }

    internal bool TryComplete(CapturedSpeechAudio utterance)
    {
        ArgumentNullException.ThrowIfNull(utterance);

        return _capture.TrySetResult(utterance);
    }

    internal bool TryFail(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return _capture.TrySetException(exception);
    }

    internal bool TryCancel(CancellationToken cancellationToken)
    {
        return _capture.TrySetCanceled(cancellationToken);
    }

    public void Dispose()
    {
        _cancellationRegistration.Dispose();
    }
}
