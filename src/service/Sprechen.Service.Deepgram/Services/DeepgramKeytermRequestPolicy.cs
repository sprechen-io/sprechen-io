using Sprechen.Service.Abstractions;

namespace Sprechen.Service.Deepgram.Services;

/// <summary>
/// Kombiniert Deepgram-Profilvokabular mit normalisierten Anfragebegriffen und prüft die Anbietergrenze.
/// </summary>
internal sealed class DeepgramKeytermRequestPolicy
{
    internal const int MaximumCount = 100;

    private readonly DeepgramOptions _options;
    private readonly SpeechKeytermPolicy _keytermPolicy = new();
    private readonly SpellingKeytermVocabulary _spellingKeyterms;
    private readonly CommandKeytermVocabulary _commandKeyterms;
    private readonly WakeWordKeytermVocabulary _wakeWordKeyterms;
    private readonly ConfirmationKeytermVocabulary _confirmationKeyterms;

    internal DeepgramKeytermRequestPolicy(
        DeepgramOptions options,
        SpellingKeytermVocabulary? spellingKeyterms,
        CommandKeytermVocabulary? commandKeyterms,
        WakeWordKeytermVocabulary? wakeWordKeyterms,
        ConfirmationKeytermVocabulary? confirmationKeyterms)
    {
        _options = options;
        _spellingKeyterms = spellingKeyterms ?? SpellingKeytermVocabulary.Default;
        _commandKeyterms = commandKeyterms ?? CommandKeytermVocabulary.Default;
        _wakeWordKeyterms = wakeWordKeyterms ?? WakeWordKeytermVocabulary.Default;
        _confirmationKeyterms = confirmationKeyterms ?? ConfirmationKeytermVocabulary.Default;
    }

    internal (IReadOnlyList<string> Keyterms, SpeechKeyterms? NormalizedRequest) Compose(
        RecognitionProfile profile,
        string? languageCode,
        SpeechKeyterms? keyterms)
    {
        IReadOnlyList<string> profileKeyterms = profile switch
        {
            RecognitionProfile.Spelling => _spellingKeyterms.Keyterms,
            RecognitionProfile.Conversational => ConversationalKeytermSet.Compose(
                _options, _commandKeyterms, _wakeWordKeyterms, _confirmationKeyterms, languageCode),
            _ => []
        };

        var normalizedKeyterms = _keytermPolicy.Normalize(keyterms);
        var composedKeyterms = ConversationalKeytermSet.Compose(profileKeyterms, normalizedKeyterms);
        Validate(composedKeyterms);
        return (composedKeyterms, normalizedKeyterms);
    }

    internal IReadOnlyList<string> GetConfirmationKeyterms(RecognitionProfile profile, string? languageCode)
        => profile == RecognitionProfile.Conversational && _options.EnableConfirmationKeyterms
            ? _confirmationKeyterms.GetKeyterms(languageCode)
            : [];

    private static void Validate(IReadOnlyList<string> keyterms)
    {
        ArgumentNullException.ThrowIfNull(keyterms);

        if (keyterms.Count > MaximumCount)
        {
            throw new InvalidOperationException(
                $"Deepgram keyterm composition exceeds the provider limit of {MaximumCount} entries.");
        }
    }
}
