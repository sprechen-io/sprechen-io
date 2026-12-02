using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.ModelRuntime.PromptTemplates;

/// <summary>Löst Hinweise zur Aktivierung, Einführung und Wiederholung auf.</summary>
public static class WakePromptText
{
    public static string GetWakeWordHintPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.ChangeLanguageWakeWordHint,
            politenessLevel,
            new Dictionary<string, string?>());

    public static string GetSessionWakeWordIntroPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.SessionWakeWordIntro,
            politenessLevel,
            new Dictionary<string, string?>());

    public static string GetStudyEntryStudyAnnouncementPrompt(string isoCode, string applicationName)
        => DialogFlowPromptTemplates.ResolvePrompt(
            isoCode,
            FormDialogPromptIds.StudyEntryStudyAnnouncement,
            new Dictionary<string, string?>
            {
                [FormPromptTemplateParameterNames.ApplicationName] = applicationName
            });

    public static string GetSessionWakeWordRecoveryHintPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.SessionWakeWordRecoveryHint,
            politenessLevel,
            new Dictionary<string, string?>());

    public static string GetSessionWakeWordRecoveryHintAlternativesPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.SessionWakeWordRecoveryHintAlternatives,
            politenessLevel,
            new Dictionary<string, string?>());

    public static string GetSessionRepeatHintPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.SessionRepeatHint,
            politenessLevel,
            new Dictionary<string, string?>());
}
