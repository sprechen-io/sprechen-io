namespace Sprechen.Service.Core.Services;

/// <summary>
/// Leitet Transkriptionsanfragen mit geprüftem und normalisiertem Sprachcode an den Anbieter weiter.
/// </summary>
internal sealed class SpeechTranscriptionOrchestrator
{
    private readonly ISpeechToTextProvider _provider;
    private readonly ISupportedLanguagesService _supportedLanguages;

    public SpeechTranscriptionOrchestrator(
        ISpeechToTextProvider provider,
        ISupportedLanguagesService supportedLanguages)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _supportedLanguages = supportedLanguages ?? throw new ArgumentNullException(nameof(supportedLanguages));
    }

    public Task<SpeechTranscript> TranscribeStreamingAsync(
        IAsyncEnumerable<byte[]> chunks,
        RequestOptions options,
        CancellationToken cancellationToken)
    {
        return _provider.TranscribeStreamingAsync(
            chunks,
            options.Mime,
            cancellationToken,
            _supportedLanguages.GetEffectiveIsoCode(options.LanguageCode),
            options.RecognitionProfile,
            options.Keyterms,
            options.ClientCorrelationId,
            options.IsDiagnostic);
    }

    public IAsyncEnumerable<SpeechTranscript> TranscribeStreamingFeed(
        IAsyncEnumerable<byte[]> chunks,
        AudioMimeType mime,
        CancellationToken cancellationToken,
        string? languageCode,
        RecognitionProfile recognitionProfile = RecognitionProfile.Conversational)
    {
        return _provider.TranscribeStreamingFeed(
            chunks,
            mime,
            cancellationToken,
            _supportedLanguages.GetEffectiveIsoCode(languageCode),
            recognitionProfile);
    }

    internal readonly record struct RequestOptions(
        AudioMimeType Mime,
        string? LanguageCode,
        RecognitionProfile RecognitionProfile,
        SpeechKeyterms? Keyterms,
        string? ClientCorrelationId,
        bool IsDiagnostic);
}
