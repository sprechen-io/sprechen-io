using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

internal sealed class SwitchPolitenessThenEchoVoiceCommandDialog(
    IUserLanguageState userLanguageState,
    ITextToSpeechPlayer textToSpeechPlayer,
    PolitenessLevel targetPolitenessLevel,
    ImmutableDictionary<string, string> preservedValuesByVariableId)
    : PreferenceChangeVoiceCommandDialog(preservedValuesByVariableId)
{
    private readonly IUserLanguageState _userLanguageState = userLanguageState ?? throw new ArgumentNullException(nameof(userLanguageState));
    private readonly ITextToSpeechPlayer _textToSpeechPlayer = textToSpeechPlayer ?? throw new ArgumentNullException(nameof(textToSpeechPlayer));
    private readonly PolitenessLevel _targetPolitenessLevel = targetPolitenessLevel;

    protected override VoiceCommandDialogResult ChangePreference(
        string applicationId,
        string? formId,
        ImmutableDictionary<string, string> preservedValuesByVariableId)
        => VoiceCommandPreferenceResults.ChangePoliteness(applicationId, formId, _targetPolitenessLevel, preservedValuesByVariableId);

    protected override Task SpeakFeedbackAsync(string languageCode, CancellationToken cancellationToken)
    {
        var selectedPolitenessLevel = _userLanguageState.SelectedPolitenessLevel ?? PolitenessLevel.Formal;
        var politenessLabel = selectedPolitenessLevel == PolitenessLevel.Informal
            ? VoiceInterfaceModelCatalog.Lexicon.Politeness.GetInformalWord(languageCode)
            : VoiceInterfaceModelCatalog.Lexicon.Politeness.GetFormalWord(languageCode);

        return _textToSpeechPlayer.SpeakAsync(politenessLabel, languageCode, cancellationToken);
    }
}
