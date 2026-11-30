using Grpc.Core;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Proto;
using Sprechen.Proto.Transport;
using SpeechGrpcClient = Sprechen.Proto.Speech.SpeechClient;

namespace Sprechen.Speech.App.GrpcInfrastructure.Services;

/// <summary>
/// Erzeugt die PCM-Anfrage und öffnet den Stream mit Ansageart und vorhandener Sitzungskennung.
/// </summary>
internal sealed class TextToSpeechStreamClient
{
    private readonly SpeechGrpcClient _languageClient;
    private readonly IUserLanguagePreferences _userLanguagePreferences;
    private readonly ISpeechSessionIdentity? _sessionIdentity;

    public TextToSpeechStreamClient(
        SpeechGrpcClient languageClient,
        IUserLanguagePreferences userLanguagePreferences,
        ISpeechSessionIdentity? sessionIdentity = null)
    {
        _languageClient = languageClient ?? throw new ArgumentNullException(nameof(languageClient));
        _userLanguagePreferences = userLanguagePreferences ?? throw new ArgumentNullException(nameof(userLanguagePreferences));
        _sessionIdentity = sessionIdentity;
    }

    public TextRequest CreateRequest(string text, string languageCode, double speechRate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (!double.IsFinite(speechRate) || speechRate <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(speechRate), speechRate, "Speech rate must be a finite positive multiplier.");
        }

        return new TextRequest
        {
            Text = text.Trim(),
            LanguageCode = (languageCode ?? string.Empty).Trim(),
            DesiredMimeType = AudioMimeType.AudioPcm,
            PolitenessLevel = MapPolitenessLevel(_userLanguagePreferences.SelectedPolitenessLevel),
            SpeechRate = (float)speechRate
        };
    }

    public AsyncServerStreamingCall<AudioResponse> Open(
        TextRequest request,
        SpokenAnnouncementKind announcementKind,
        CancellationToken cancellationToken)
    {
        var headers = SprechenGrpcAnnouncementMetadata.CreateHeaders(announcementKind.ToString());
        if (_sessionIdentity is not null)
        {
            SprechenGrpcSessionMetadata.AddOrReplaceSessionId(headers, _sessionIdentity.SessionId);
        }

        return _languageClient.TextToSpeechToStream(request, headers: headers, cancellationToken: cancellationToken);
    }

    private static TextToSpeechPolitenessLevel MapPolitenessLevel(PolitenessLevel? politenessLevel)
        => politenessLevel switch
        {
            PolitenessLevel.Formal => TextToSpeechPolitenessLevel.TtsPolitenessFormal,
            PolitenessLevel.Informal => TextToSpeechPolitenessLevel.TtsPolitenessInformal,
            _ => TextToSpeechPolitenessLevel.TtsPolitenessUnspecified
        };
}
