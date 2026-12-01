using System.Collections.Immutable;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogFixture
{
    internal static Task<VoiceCommandDialogResult> ExecuteEmptySessionAsync(
        FormVoiceCommandDialog dialog,
        string languageCode,
        string applicationId,
        string? formId)
        => dialog.ExecuteAsync(
            languageCode,
            applicationId,
            formId,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

    internal static FormVoiceCommandDialog CreateDialog(
        ISpeechInteractionSignals messageBus,
        ISpeechInputClient speechClient,
        ITextToSpeechPlayer textToSpeechPlayer,
        IFormsCatalogDataClient mdaCatalog,
        IMdaFormContractDataClient mdaFormContracts,
        IEvaluationTelemetry telemetry,
        ISystemClock? cancelHandlerClock = null)
    {
        var speechService = FormVoiceCommandSpeechServiceTestFactory.CreateForDialog(
            telemetry, messageBus, speechClient, textToSpeechPlayer);
        var sharedVariableAnnouncementService = new FormVoiceCommandSharedVariableAnnouncementService(
            speechService,
            new SharedVariableAnnouncementContentResolver(
                new SharedVariableAnnouncementLabelResolver(),
                new SharedVariableAnnouncementSourceResolver()),
            new SharedVariableAnnouncementPromptResolver());
        var promptService = new FormVoiceCommandPromptService(speechService, sharedVariableAnnouncementService);
        var submissionService = new FormVoiceCommandSubmissionService(telemetry, speechService);
        var router = FormVoiceCommandDialogCommandRouterFixture.Create(
            telemetry, speechService, promptService, submissionService, cancelHandlerClock);
        var sessionRunner = FormVoiceCommandDialogSessionFixture.CreateRunner(
            messageBus, telemetry, speechService, promptService, submissionService, router);
        var contextLoader = new FormVoiceCommandContextLoader(
            new FormVoiceCommandCatalogSnapshotLoader(
                mdaCatalog,
                Mock.Of<IVoiceDialogSettingsOverrideStore>(),
                NullLogger<FormVoiceCommandCatalogSnapshotLoader>.Instance),
            new FormVoiceCommandContractLoader(
                mdaFormContracts,
                NullLogger<FormVoiceCommandContractLoader>.Instance),
            new SharedVariableResolver(),
            new UserLanguageState(),
            new FixedWakeWordProvider(["Okay"]));

        return new FormVoiceCommandDialog(contextLoader, sessionRunner);
    }
}
