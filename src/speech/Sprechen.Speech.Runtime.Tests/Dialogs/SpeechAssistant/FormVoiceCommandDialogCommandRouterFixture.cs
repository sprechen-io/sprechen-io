using Sprechen.Speech.LanguageContracts;
using SpeechSupportedLanguage = Sprechen.Speech.LanguageContracts.SupportedLanguage;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogCommandRouterFixture
{
    internal static FormVoiceCommandGlobalCommandRouter Create(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandPromptService promptService,
        IFormVoiceCommandSubmissionService submissionService,
        ISystemClock? cancelHandlerClock)
    {
        var formMatcher = new FormVoiceCommandFormMatcher();
        var languageResolver = new LanguageChangeTargetResolver(CreateLanguageCatalog());
        var politenessResolver = new FormVoiceCommandPolitenessResolver();
        var handlers = new IFormVoiceCommandGlobalCommandHandler[]
        {
            new FormVoiceCommandNavigationHandler(telemetry, submissionService, speechService),
            new FormVoiceCommandHelpHandler(promptService),
            new FormVoiceCommandStatusHandler(telemetry, speechService),
            new FormVoiceCommandDiscoveryHandler(speechService),
            new FormVoiceCommandJumpHandler(telemetry, speechService),
            new FormVoiceCommandInputModeHandler(telemetry, speechService),
            new FormVoiceCommandErrorHandler(telemetry, speechService),
            new FormVoiceCommandSubmitHandler(submissionService),
            new FormVoiceCommandCancelHandler(
                cancelHandlerClock ?? new FixedClock(new DateTimeOffset(2026, 2, 8, 15, 0, 0, TimeSpan.Zero)),
                telemetry,
                speechService),
            new FormVoiceCommandFormStatusHandler(telemetry, speechService),
            new FormVoiceCommandChangeLanguageHandler(telemetry, languageResolver, speechService),
            new FormVoiceCommandChangePolitenessHandler(telemetry, politenessResolver, speechService),
            CreateSwitchFormHandler(telemetry, formMatcher, speechService)
        };
        return new FormVoiceCommandGlobalCommandRouter(handlers);
    }

    private static FormVoiceCommandSwitchFormHandler CreateSwitchFormHandler(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandFormMatcher formMatcher,
        IFormVoiceCommandSpeechService speechService)
        => new(
            new FormVoiceCommandSwitchFormNavigationExit(telemetry, speechService),
            new FormVoiceCommandSwitchFormTargetResolver(telemetry, formMatcher, speechService),
            new FormVoiceCommandSwitchFormPrerequisiteGuard(
                telemetry,
                speechService,
                new FormVoiceCommandSwitchFormPrerequisiteResolver()),
            new FormVoiceCommandSwitchFormConfirmationFlow(speechService));

    private static ILanguageCatalog CreateLanguageCatalog()
    {
        return new VoiceInterfaceLanguageCatalog(
            new SupportedLanguages(
                VoiceInterfaceModelCatalog.DefaultLanguage,
                VoiceInterfaceModelCatalog.SupportedLanguages
                    .Select(isoCode => new SpeechSupportedLanguage(
                        isoCode,
                        ResolveLanguageEndonym(isoCode)))
                    .ToArray()));
    }

    private static string ResolveLanguageEndonym(string isoCode)
    {
        if (VoiceInterfaceModelCatalog.Resources.TryGetResourceText(
                $"voice.languageName.{isoCode}",
                isoCode,
                out var endonym))
        {
            return endonym;
        }

        return isoCode;
    }
}
