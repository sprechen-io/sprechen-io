using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

internal sealed class SwitchLanguageThenEchoVoiceCommandDialog(
    ISpeechInputClient speechInputClient,
    ITextToSpeechPlayer textToSpeechPlayer,
    string targetIsoCode,
    ImmutableDictionary<string, string> preservedValuesByVariableId)
    : PreferenceChangeVoiceCommandDialog(preservedValuesByVariableId)
{
    private readonly ISpeechInputClient _speechInputClient = speechInputClient ?? throw new ArgumentNullException(nameof(speechInputClient));
    private readonly ITextToSpeechPlayer _textToSpeechPlayer = textToSpeechPlayer ?? throw new ArgumentNullException(nameof(textToSpeechPlayer));
    private readonly string _targetIsoCode = IsoCode.TryNormalizeIso6391(targetIsoCode)
        ?? throw new ArgumentException("Expected ISO 639-1 language code.", nameof(targetIsoCode));

    protected override VoiceCommandDialogResult ChangePreference(
        string applicationId,
        string? formId,
        ImmutableDictionary<string, string> preservedValuesByVariableId)
        => VoiceCommandPreferenceResults.ChangeLanguage(applicationId, formId, _targetIsoCode, preservedValuesByVariableId);

    protected override async Task SpeakFeedbackAsync(string languageCode, CancellationToken cancellationToken)
    {
        var utterance = await _speechInputClient.RecordAsync(cancellationToken).ConfigureAwait(false);
        var transcript = await _speechInputClient.SpeechToTextAsync(utterance, languageCode, RecognitionProfile.Conversational, cancellationToken).ConfigureAwait(false);
        var text = transcript.Text?.Trim() ?? string.Empty;
        await _textToSpeechPlayer.SpeakAsync(text, languageCode, cancellationToken).ConfigureAwait(false);
    }
}
