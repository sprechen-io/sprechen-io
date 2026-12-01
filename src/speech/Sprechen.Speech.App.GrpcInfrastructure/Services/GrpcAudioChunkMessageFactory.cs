using Google.Protobuf;
using Sprechen.Proto;
using AppKeytermComposition = Sprechen.Speech.App.Contracts.Services.KeytermComposition;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;
using AppSpeechKeyterms = Sprechen.Speech.App.Contracts.Services.SpeechKeyterms;

namespace Sprechen.Speech.App.GrpcInfrastructure.Services;

/// <summary>
/// Erzeugt gRPC-Audioblöcke und fügt Sprachcode, Erkennungsprofil, Schlüsselbegriffe
/// und Diagnosekennzeichen bei Bedarf einmalig dem ersten gesendeten Block hinzu.
/// </summary>
internal sealed class GrpcAudioChunkMessageFactory
{
    private readonly AudioMimeType _mimeType;
    private AudioChunk? _firstChunk;
    private AppSpeechKeyterms? _pendingKeyterms;

    public GrpcAudioChunkMessageFactory(
        SpeechAudioMimeType mimeType,
        string? languageCode,
        AppRecognitionProfile recognitionProfile = AppRecognitionProfile.Conversational,
        AppSpeechKeyterms? keyterms = null,
        bool isDiagnostic = false)
    {
        _mimeType = SpeechAudioMimeTypeGrpcMapper.ToProto(mimeType);
        _firstChunk = new AudioChunk
        {
            LanguageCode = languageCode?.Trim() ?? string.Empty,
            DiagnosticSession = isDiagnostic
        };
        if (recognitionProfile != AppRecognitionProfile.Conversational)
        {
            _firstChunk.RecognitionProfile = RecognitionProfileGrpcMapper.ToProto(recognitionProfile);
        }

        _pendingKeyterms = keyterms;
    }

    public AudioChunk Create(byte[] chunk)
    {
        ArgumentNullException.ThrowIfNull(chunk);

        var data = ByteString.CopyFrom(chunk);
        var message = _firstChunk ?? new AudioChunk();
        _firstChunk = null;
        message.Data = data;
        message.MimeType = _mimeType;
        WritePendingKeyterms(message);
        return message;
    }

    private void WritePendingKeyterms(AudioChunk message)
    {
        var keyterms = _pendingKeyterms;
        // Eine leere Standardliste bleibt ausstehend, falls der Aufrufer sie später befüllt.
        if (keyterms is null || (keyterms.Terms.Count == 0 && keyterms.Composition == AppKeytermComposition.WithServerBase))
        {
            return;
        }

        message.Keyterms.AddRange(keyterms.Terms);
        // Eine ausdrücklich leere Liste ohne Serverwortschatz braucht das separate Feld.
        if (keyterms.Composition != AppKeytermComposition.WithServerBase)
        {
            message.KeytermComposition = KeytermCompositionGrpcMapper.ToProto(keyterms.Composition);
        }

        _pendingKeyterms = null;
    }
}
