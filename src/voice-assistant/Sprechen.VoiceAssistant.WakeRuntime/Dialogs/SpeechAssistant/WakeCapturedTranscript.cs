using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.WakeRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Verbindet das erkannte Transkript mit dem vor der Transkription erfassten Aufnahmezeitpunkt.
/// </summary>
internal readonly record struct WakeCapturedTranscript(SpeechTranscript Transcript, DateTimeOffset CapturedAt);
