namespace Sprechen.Service.Abstractions;

/// <summary>
/// Format und Erkennungsoptionen für die abschließende Transkription eines Audiostroms.
/// </summary>
/// <param name="Mime">Format der übergebenen Audiodaten.</param>
public readonly record struct SpeechTranscriptionRequest(AudioMimeType Mime)
{
    /// <summary>Angeforderte Sprache. Der aufrufende Dienst prüft den Sprachcode.</summary>
    public string? LanguageCode { get; init; }

    /// <summary>Erkennungsprofil für Gespräche, Buchstabieren oder Ziffern.</summary>
    public RecognitionProfile RecognitionProfile { get; init; } = RecognitionProfile.Conversational;

    /// <summary>Optionale Begriffe und Regel zur Ergänzung des Serverwortschatzes.</summary>
    public SpeechKeyterms? Keyterms { get; init; }

    /// <summary>Optionale Korrelationskennung des Aufrufers.</summary>
    public string? ClientCorrelationId { get; init; }

    /// <summary>Kennzeichnet eine ausdrücklich angeforderte Diagnosesitzung.</summary>
    public bool IsDiagnostic { get; init; }
}
