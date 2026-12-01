using Deepgram.Models.Listen.v1.REST;
using Sprechen.Service.Abstractions;

namespace Sprechen.Service.Deepgram.Services;

/// <summary>
/// Erstellt das REST-Anfrageschema und ermittelt die zugehörigen Begriffszähler.
/// </summary>
internal sealed class DeepgramPrerecordedSchemaFactory
{
    private readonly DeepgramOptions _options;
    private readonly DeepgramKeytermRequestPolicy _requestKeytermPolicy;

    internal DeepgramPrerecordedSchemaFactory(
        DeepgramOptions options,
        SpellingKeytermVocabulary? spellingKeyterms = null,
        CommandKeytermVocabulary? commandKeyterms = null,
        WakeWordKeytermVocabulary? wakeWordKeyterms = null,
        ConfirmationKeytermVocabulary? confirmationKeyterms = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _requestKeytermPolicy = new(options, spellingKeyterms, commandKeyterms, wakeWordKeyterms, confirmationKeyterms);
    }

    internal DeepgramPrerecordedSchemaComposition Compose(
        string? languageCode,
        RecognitionProfile profile,
        SpeechKeyterms? keyterms = null)
    {
        var formatting = DeepgramRecognitionFormattingFlags.FromProfile(profile);
        var schema = new PreRecordedSchema
        {
            Model = _options.SttModel,
            SmartFormat = formatting.SmartFormat,
            Punctuate = formatting.Punctuate,
            DetectLanguage = string.IsNullOrWhiteSpace(languageCode)
        };

        if (formatting.Numerals is { } numerals)
        {
            schema.Numerals = numerals;
        }

        var (composedKeyterms, normalizedRequest) = _requestKeytermPolicy.Compose(profile, languageCode, keyterms);
        if (composedKeyterms.Count > 0)
        {
            schema.Keyterm = [.. composedKeyterms];
        }

        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            schema.Language = languageCode.Trim();
        }

        var finalKeyterms = schema.Keyterm ?? [];
        var finalKeytermSet = new HashSet<string>(finalKeyterms, StringComparer.Ordinal);
        var confirmationKeyterms = _requestKeytermPolicy.GetConfirmationKeyterms(profile, languageCode);
        var requestedKeyterms = ConversationalKeytermSet.Union([], normalizedRequest?.Terms);

        return new DeepgramPrerecordedSchemaComposition(
            schema,
            finalKeyterms.Count,
            CountAppliedKeyterms(confirmationKeyterms, finalKeytermSet),
            requestedKeyterms.Count,
            CountAppliedKeyterms(requestedKeyterms, finalKeytermSet));
    }

    private static int CountAppliedKeyterms(
        IReadOnlyList<string> sourceKeyterms,
        IReadOnlySet<string> finalKeyterms)
        => sourceKeyterms.Count(finalKeyterms.Contains);
}
