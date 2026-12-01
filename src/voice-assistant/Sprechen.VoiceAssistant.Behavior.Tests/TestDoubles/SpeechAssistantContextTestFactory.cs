using Microsoft.Extensions.Logging;
using Moq;

namespace Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

internal static class SpeechAssistantContextTestFactory
{
    public static SpeechAssistantContext Create(
        ISpeechInteractionSignals interactionSignals,
        SpeechAssistantSetupDependencies setup,
        SpeechAssistantTestInput input,
        SpeechAssistantPlaybackDependencies playback,
        IWakeWordProvider wakeWordProvider,
        SpeechAssistantDialogDependencies dialogs,
        ILogger<ISpeechAssistantService> logger)
    {
        var speechInputClient = input.SpeechInputClient;
        ArgumentNullException.ThrowIfNull(interactionSignals);
        ArgumentNullException.ThrowIfNull(speechInputClient);
        ArgumentNullException.ThrowIfNull(wakeWordProvider);
        ArgumentNullException.ThrowIfNull(logger);

        var trace = Mock.Of<ISpeechAssistantTrace>();
        return new SpeechAssistantContext(
            new SpeechAssistantInteractionDependencies(
                interactionSignals,
                new SpeechAssistantCaptureDependencies(
                    speechInputClient,
                    speechInputClient,
                    input.RecordingIndicator ?? interactionSignals),
                SpeechAssistantWakeWordTestFixture.Create(speechInputClient, wakeWordProvider),
                playback,
                trace,
                logger),
            setup,
            dialogs,
            Mock.Of<IEvaluationSessionTelemetry>());
    }

    public static SpeechAssistantSetupDependencies CreateSetup(
        IUserLanguageState userLanguageState,
        IFormsCatalogDataClient? formsCatalogDataClient = null)
    {
        ArgumentNullException.ThrowIfNull(userLanguageState);

        return new SpeechAssistantSetupDependencies(
            userLanguageState,
            new InMemoryUserLanguageSettingsWorkflow(
                userLanguageState,
                new InMemoryUserLanguageSettingsStore()),
            new CatalogWordSessionEntryCancelVocabulary(),
            StudyDirectEntryTestFixture.Create(formsCatalogDataClient));
    }

    public static SpeechAssistantDialogDependencies CreateDialogs(
        IFormsCatalogDialog applicationCatalogDialog,
        IFormSelectionDialog formSelectionDialog,
        IVoiceCommandDialog voiceCommandDialog)
        => new(
            applicationCatalogDialog,
            formSelectionDialog,
            voiceCommandDialog,
            Mock.Of<IFormSilentInputTransaction>(),
            new AcceptingFormSurfaceController(),
            Mock.Of<ISpeechAssistantFormSurfaceState>());
}

internal sealed record SpeechAssistantTestInput(
    ISpeechInputClient SpeechInputClient,
    ISpeechCaptureRecordingIndicator? RecordingIndicator = null);
