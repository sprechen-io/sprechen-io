namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>Format, Segmentierung und Cursor eines einzelnen Aufnahmeversuchs.</summary>
internal readonly record struct CaptureAttemptSettings(
    SpeechAudioMimeType MimeType,
    int SilenceDebounceMs,
    SpeechCaptureStartContext StartContext,
    SpeechCaptureModeBehavior Behavior,
    TimeSpan? InitialSilenceTimeout,
    SampleCursor? StartCursor);
