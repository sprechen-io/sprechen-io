namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Bündelt Spracheinstellungen, Abbruchwortschatz und Studieneinstieg für den Sitzungsstart.
/// </summary>
internal sealed class SpeechAssistantSetupDependencies
{
    public SpeechAssistantSetupDependencies(
        IUserLanguageState userLanguageState,
        IUserLanguageSettingsWorkflow userLanguageSettingsWorkflow,
        ISessionEntryCancelVocabulary sessionEntryCancelVocabulary,
        StudyDirectEntry studyDirectEntry)
    {
        UserLanguageState = userLanguageState ?? throw new ArgumentNullException(nameof(userLanguageState));
        UserLanguageSettingsWorkflow = userLanguageSettingsWorkflow ?? throw new ArgumentNullException(nameof(userLanguageSettingsWorkflow));
        SessionEntryCancelVocabulary = sessionEntryCancelVocabulary ?? throw new ArgumentNullException(nameof(sessionEntryCancelVocabulary));
        StudyDirectEntry = studyDirectEntry ?? throw new ArgumentNullException(nameof(studyDirectEntry));
    }

    public IUserLanguageState UserLanguageState { get; }

    public IUserLanguageSettingsWorkflow UserLanguageSettingsWorkflow { get; }

    public ISessionEntryCancelVocabulary SessionEntryCancelVocabulary { get; }

    public StudyDirectEntry StudyDirectEntry { get; }
}
