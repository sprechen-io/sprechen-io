namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Verbindet den Segmentierer mit dem wartenden Aufrufer und der Abbruchregistrierung,
/// damit Erfolg, Fehler und Abbruch dieselbe Segmentaufnahme abschließen.
/// </summary>
internal sealed class ActiveSegmentSlot : CaptureSlot
{
    internal ActiveSegmentSlot(PcmSpeechCaptureSegmenter segmenter)
        : base(segmenter)
    {
    }

    internal void RegisterCancellation(
        CancellationToken cancellationToken,
        Action<ActiveSegmentSlot, CancellationToken> cancelSlot)
    {
        RegisterCancellation(
            cancellationToken,
            this,
            cancelSlot,
            "A active segment slot can only register cancellation once.");
    }
}
