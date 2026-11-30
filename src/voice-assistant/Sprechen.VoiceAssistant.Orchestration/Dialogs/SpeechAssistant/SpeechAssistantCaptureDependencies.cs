using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Bündelt Aufnahme, Aufnahmeindikator und die gemeinsame Verarbeitung der Erkennungsaufträge.
/// </summary>
internal sealed class SpeechAssistantCaptureDependencies
{
    public SpeechAssistantCaptureDependencies(
        ISpeechCaptureClient speechCaptureClient,
        ISpeechRecognitionClient speechRecognitionClient,
        ISpeechCaptureRecordingIndicator speechCaptureRecordingIndicator,
        SpeechRecognitionWorker? speechRecognitionWorker = null)
    {
        SpeechCaptureClient = speechCaptureClient ?? throw new ArgumentNullException(nameof(speechCaptureClient));
        SpeechRecognitionClient = speechRecognitionClient ?? throw new ArgumentNullException(nameof(speechRecognitionClient));
        SpeechCaptureRecordingIndicator = speechCaptureRecordingIndicator ?? throw new ArgumentNullException(nameof(speechCaptureRecordingIndicator));
        // Ohne vorgegebene Auftragsverarbeitung eine Standardinstanz für den Client anlegen.
        // So nutzen auch vereinfachte Zusammenstellungen dieselbe Auftragsplanung.
        SpeechRecognitionWorker = speechRecognitionWorker ?? new SpeechRecognitionWorker(speechRecognitionClient);
    }

    public ISpeechCaptureClient SpeechCaptureClient { get; }

    public ISpeechRecognitionClient SpeechRecognitionClient { get; }

    /// <summary>
    /// Stellt den gesondert komponierten Aufnahmeindikator bereit. Die Clientregistrierung ergänzt
    /// diesen Port für Fragezüge um Bereitschafts- und Verarbeitungstöne.
    /// </summary>
    public ISpeechCaptureRecordingIndicator SpeechCaptureRecordingIndicator { get; }

    /// <summary>
    /// Stellt die gemeinsame Verarbeitung der Erkennungsaufträge bereit.
    /// Die Effekte reichen dort ihre Aufträge ein.
    /// </summary>
    public SpeechRecognitionWorker SpeechRecognitionWorker { get; }
}
