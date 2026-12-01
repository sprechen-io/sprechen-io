namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Löst die anfängliche Sitzungssprache auf und übergibt sie dem Einstellungsablauf, bevor das
/// Einstiegsangebot eine Korrektur dieser Auswahl anbietet.
/// </summary>
internal sealed class SpeechAssistantLanguageInitializer
{
    private readonly IUserLanguageState _userLanguageState;
    private readonly IUserLanguageSettingsWorkflow _userLanguageSettingsWorkflow;

    public SpeechAssistantLanguageInitializer(
        IUserLanguageState userLanguageState,
        IUserLanguageSettingsWorkflow userLanguageSettingsWorkflow)
    {
        _userLanguageState = userLanguageState ?? throw new ArgumentNullException(nameof(userLanguageState));
        _userLanguageSettingsWorkflow = userLanguageSettingsWorkflow ?? throw new ArgumentNullException(nameof(userLanguageSettingsWorkflow));
    }

    public async ValueTask<string> InitializeAsync(CancellationToken cancellationToken)
    {
        var selectedIsoCode = SpeechAssistantSelectedIsoCodeResolver.Resolve(_userLanguageState.SelectedIsoCode);
        await _userLanguageSettingsWorkflow
            .SaveSelectedLanguageAsync(selectedIsoCode, cancellationToken)
            .ConfigureAwait(false);

        return selectedIsoCode;
    }
}
