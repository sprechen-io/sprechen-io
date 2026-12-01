using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantServiceTestSetup
{
    internal static SpeechAssistantContext CreateContext(
        IUserLanguageState userLanguageState,
        IUserLanguageSettingsWorkflow settingsWorkflow,
        ITextToSpeechPlayer? textToSpeech = null,
        IFormsCatalogDataClient? formsCatalogDataClient = null,
        IStudyTelemetryContext? studyTelemetryContext = null,
        IOperationalProbeSession? operationalProbeSession = null)
    {
        return SpeechAssistantContextTestFactory.Create(
            SpeechInteractionSignalsTestFactory.Create(Mock.Of<IClientMessageBus>()),
            SpeechAssistantContextTestFactory.CreateSetup(
                userLanguageState,
                settingsWorkflow,
                formsCatalogDataClient: formsCatalogDataClient,
                studyTelemetryContext: studyTelemetryContext,
                operationalProbeSession: operationalProbeSession),
            new(
                Mock.Of<ISpeechInputClient>(),
                null,
                Mock.Of<ISpeechInputClient>()),
            new(
                textToSpeech ?? Mock.Of<ITextToSpeechPlayer>(),
                Mock.Of<IEarconPlayer>()),
            SpeechAssistantContextTestFactory.CreateWakeDetection(Mock.Of<IWakeWordProvider>()),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new NoOpFormsCatalogDialog(),
                new NoOpFormSelectionDialog(),
                Mock.Of<IVoiceCommandDialog>()),
            new(NullLogger<SpeechAssistantService>.Instance));
    }

    internal static Mock<IUserLanguageSettingsWorkflow> CreateSettingsWorkflow(
        UserLanguageState state,
        string expectedIsoCode)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedIsoCode);

        var workflow = new Mock<IUserLanguageSettingsWorkflow>(MockBehavior.Strict);
        workflow.Setup(w => w.SaveSelectedLanguageAsync(expectedIsoCode, It.IsAny<CancellationToken>()))
            .Returns((string? isoCode, CancellationToken _) => ValueTask.FromResult(SetLanguage(state, isoCode!)));

        return workflow;
    }

    internal static Mock<IDialogHost<SpeechAssistantEvent>> CreateHostAcceptingLanguageInterrupt()
    {
        var host = new Mock<IDialogHost<SpeechAssistantEvent>>(MockBehavior.Strict);
        host.Setup(h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        host.Setup(h => h.DispatchToActiveAsync(
                It.IsAny<SpeechAssistantLanguageSelectedEvent>(),
                DispatchMode.Interrupt,
                It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        return host;
    }

    private static UserLanguageSettings SetLanguage(UserLanguageState state, string isoCode)
    {
        state.SetSelectedIsoCode(isoCode);
        return new UserLanguageSettings(isoCode, state.SelectedPolitenessLevel);
    }
}
