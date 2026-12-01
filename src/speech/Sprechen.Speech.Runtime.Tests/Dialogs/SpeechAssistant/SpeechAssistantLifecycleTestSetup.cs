using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantLifecycleTestSetup
{
    internal static Mock<IDialogHost<SpeechAssistantEvent>> CreateHost()
    {
        var host = new Mock<IDialogHost<SpeechAssistantEvent>>(MockBehavior.Strict);
        host.Setup(h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        host.Setup(h => h.DisposeAsync())
            .Returns(ValueTask.CompletedTask);

        return host;
    }

    internal static Mock<ISpeechCaptureClient> CreateSpeechCaptureClient()
    {
        var speechCaptureClient = new Mock<ISpeechCaptureClient>(MockBehavior.Strict);
        speechCaptureClient.Setup(c => c.StopAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return speechCaptureClient;
    }

    internal static SpeechAssistantContext CreateContext(
        ISpeechCaptureClient speechCaptureClient,
        ISpeechInteractionSignals? speechInteractionSignals = null,
        ILogger<ISpeechAssistantService>? logger = null)
    {
        return SpeechAssistantContextTestFactory.Create(
            speechInteractionSignals ?? SpeechInteractionSignalsTestFactory.Create(Mock.Of<IClientMessageBus>()),
            SpeechAssistantContextTestFactory.CreateSetup(
                new UserLanguageState(),
                Mock.Of<IUserLanguageSettingsWorkflow>()),
            new(speechCaptureClient, null, Mock.Of<ISpeechInputClient>()),
            new(Mock.Of<ITextToSpeechPlayer>(), Mock.Of<IEarconPlayer>()),
            SpeechAssistantContextTestFactory.CreateWakeDetection(Mock.Of<IWakeWordProvider>()),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new NoOpFormsCatalogDialog(),
                new NoOpFormSelectionDialog(),
                Mock.Of<IVoiceCommandDialog>()),
            new(logger ?? NullLogger<SpeechAssistantService>.Instance));
    }
}
