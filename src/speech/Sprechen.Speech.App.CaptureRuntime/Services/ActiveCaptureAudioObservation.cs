namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Bewahrt die Messwerte des Aufnahmefensters für den Abschlussbericht auf.
/// Mehrere Übernahmen behalten die höchsten Pegel- und Framewerte sowie die jüngste Schwellenentscheidung.
/// </summary>
internal sealed class ActiveCaptureAudioObservation
{
    private int _peakAmplitude;
    private int _estimatedFloor;
    private int _appliedOnsetThreshold;
    private int _observedFrames;

    internal int PeakAmplitude => _peakAmplitude;
    internal int EstimatedFloor => _estimatedFloor;
    internal int AppliedOnsetThreshold => _appliedOnsetThreshold;
    internal int ObservedFrames => _observedFrames;

    internal void Reset()
    {
        _peakAmplitude = 0;
        _estimatedFloor = 0;
        _appliedOnsetThreshold = 0;
        _observedFrames = 0;
    }

    internal void ObservePeakAmplitude(int peakAmplitude)
    {
        if (peakAmplitude > _peakAmplitude)
        {
            _peakAmplitude = peakAmplitude;
        }
    }

    internal void ObserveOnsetDecision(int estimatedFloor, int appliedOnsetThreshold)
    {
        _estimatedFloor = estimatedFloor;
        _appliedOnsetThreshold = appliedOnsetThreshold;
    }

    internal void ObserveArrivedFrames(int observedFrames)
    {
        if (observedFrames > _observedFrames)
        {
            _observedFrames = observedFrames;
        }
    }

    /// <summary>Erkennt digitale Stille an vorhandenen Frames mit Höchstamplitude null.</summary>
    internal string ResolveNoSpeechOutcome()
        => _observedFrames > 0 && _peakAmplitude == 0 ? "digital_silence" : "no_speech";
}
