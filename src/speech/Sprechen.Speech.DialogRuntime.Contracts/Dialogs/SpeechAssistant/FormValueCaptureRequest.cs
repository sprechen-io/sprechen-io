using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

/// <summary>
/// Ansage, Aufnahme und Erkennung für eine Antwort im Formulardialog.
/// </summary>
public readonly record struct FormValueCaptureRequest
{
    /// <summary>Vor der Aufnahme angekündigte Eingabeaufforderung.</summary>
    public required string Prompt { get; init; }

    /// <summary>Sprache der Ansage und der angeforderten Erkennung.</summary>
    public required string IsoCode { get; init; }

    /// <summary>Einstellungen für Wiedergabe, Aufnahmefenster und Eingaberückmeldung.</summary>
    public required FormVoiceCommandCaptureSettings CaptureSettings { get; init; }

    /// <summary>Wird beim Übergang zum Zuhören aufgerufen.</summary>
    public required Action OnStartListening { get; init; }

    /// <summary>Optionaler Kontext für die Erfassung des Aufnahmeablaufs.</summary>
    public SpeechCaptureTelemetryContext? TelemetryContext { get; init; }

    /// <summary>Erkennungsprofil für den erwarteten Feldwert.</summary>
    public required RecognitionProfile RecognitionProfile { get; init; }

    /// <summary>Optionale Erkennungshinweise und Regel für den Serverwortschatz.</summary>
    public SpeechKeyterms? Keyterms { get; init; }
}
