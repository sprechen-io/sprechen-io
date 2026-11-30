namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Hält den Segmentierer und den Abschluss eines laufenden Aufnahmeversuchs zusammen,
/// damit der Bericht dessen Amplitude und Framezahl vor der Freigabe lesen kann.
/// </summary>
internal sealed class ActiveCaptureSlot : CaptureSlot
{
    internal ActiveCaptureSlot(PcmSpeechCaptureSegmenter segmenter, SpeechCaptureModeBehavior modeBehavior)
        : base(segmenter)
    {
        ModeBehavior = modeBehavior;
    }

    internal SpeechCaptureModeBehavior ModeBehavior { get; }

    internal void RegisterCancellation(
        CancellationToken cancellationToken,
        Action<ActiveCaptureSlot, CancellationToken> cancelSlot)
    {
        RegisterCancellation(
            cancellationToken,
            this,
            cancelSlot,
            "An active capture slot can only register cancellation once.");
    }
}
