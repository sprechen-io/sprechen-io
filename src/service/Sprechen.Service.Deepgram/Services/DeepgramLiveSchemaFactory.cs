using Deepgram.Models.Listen.v2.WebSocket;
using Sprechen.Service.Abstractions;

namespace Sprechen.Service.Deepgram.Services;

/// <summary>
/// Erstellt das Live-Anfrageschema für PCM aus Erkennungsprofil, Sprache und Begriffen.
/// </summary>
internal sealed class DeepgramLiveSchemaFactory
{
    private const int PcmSampleRateHz = 16_000;
    private const int PcmChannels = 1;
    private const string PcmEncoding = "linear16";

    private readonly DeepgramOptions _options;
    private readonly DeepgramKeytermRequestPolicy _requestKeytermPolicy;

    internal DeepgramLiveSchemaFactory(
        DeepgramOptions options,
        SpellingKeytermVocabulary? spellingKeyterms = null,
        CommandKeytermVocabulary? commandKeyterms = null,
        WakeWordKeytermVocabulary? wakeWordKeyterms = null,
        ConfirmationKeytermVocabulary? confirmationKeyterms = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _requestKeytermPolicy = new(options, spellingKeyterms, commandKeyterms, wakeWordKeyterms, confirmationKeyterms);
    }

    internal LiveSchema CreateLowLatency(
        AudioMimeType mime,
        string? languageCode,
        RecognitionProfile profile,
        SpeechKeyterms? keyterms = null)
    {
        ValidateMimeType(mime);

        var formatting = DeepgramRecognitionFormattingFlags.FromProfile(profile);
        var schema = new LiveSchema
        {
            Model = _options.SttModel,
            SmartFormat = formatting.SmartFormat,
            Punctuate = formatting.Punctuate,
            InterimResults = true,
            NoDelay = true,
            Encoding = PcmEncoding,
            SampleRate = PcmSampleRateHz,
            Channels = PcmChannels
        };

        if (formatting.Numerals is { } numerals)
        {
            schema.Numerals = numerals;
        }

        var (composedKeyterms, _) = _requestKeytermPolicy.Compose(profile, languageCode, keyterms);
        if (composedKeyterms.Count > 0)
        {
            schema.Keyterm = [.. composedKeyterms];
        }

        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            schema.Language = languageCode.Trim();
        }
        else
        {
            schema.Extra = new Dictionary<string, string> { ["detect_language"] = "true" };
        }

        return schema;
    }

    internal void ValidateMimeType(AudioMimeType mime)
    {
        if (mime != AudioMimeType.Pcm)
        {
            throw new InvalidOperationException($"Deepgram live transcription requires {AudioMimeType.Pcm} audio. Received '{mime}'.");
        }
    }
}
