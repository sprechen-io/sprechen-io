namespace Sprechen.Service.Abstractions;

/// <summary>
/// Schnittstelle der Anwendung für die Audiotranskription.
/// </summary>
public interface ISpeechToTextService
{
    /// <summary>
    /// Transkribiert einen Audiostrom und liefert das abschließende Ergebnis.
    /// </summary>
    Task<SpeechTranscript> TranscribeStreamingAsync(
        IAsyncEnumerable<byte[]> chunks,
        SpeechTranscriptionRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Transkribiert einen Audiostrom und liefert fortlaufend Ergebnisse.
    /// </summary>
    IAsyncEnumerable<SpeechTranscript> TranscribeStreamingFeed(IAsyncEnumerable<byte[]> chunks, AudioMimeType mime, CancellationToken ct, string? languageCode, RecognitionProfile recognitionProfile = RecognitionProfile.Conversational);
}
