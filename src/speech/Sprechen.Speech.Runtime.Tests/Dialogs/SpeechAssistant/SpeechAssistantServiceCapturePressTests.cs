using Moq;
using Sprechen.Speech.State;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant.Exceptions;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantServiceTestCollection))]
public sealed class SpeechAssistantServiceCapturePressTests
{
    [Fact]
    public async Task HandleSpeechCapturePressAsync_WhenStarted_DispatchesPressedEvent()
    {
        var (assistant, host, settingsWorkflow) = CreateCapturePressService();
        await using var service = assistant;

        await service.StartAsync(CancellationToken.None);
        await service.HandleSpeechCapturePressAsync(CancellationToken.None);

        host.VerifyAll();
        host.Verify(
            h => h.DispatchToActiveAsync(
                It.IsAny<SpeechAssistantPressedEvent>(),
                It.IsAny<DispatchMode>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        settingsWorkflow.Verify(
            w => w.SaveSelectedLanguageAsync(VoiceInterfaceModelCatalog.DefaultLanguage, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleSpeechCapturePressAsync_WhenCalledAgain_DispatchesPressedEventEveryTime()
    {
        var (assistant, host, settingsWorkflow) = CreateCapturePressService();
        await using var service = assistant;

        await service.StartAsync(CancellationToken.None);
        await service.HandleSpeechCapturePressAsync(CancellationToken.None);
        await service.HandleSpeechCapturePressAsync(CancellationToken.None);

        host.VerifyAll();
        host.Verify(
            h => h.DispatchToActiveAsync(
                It.IsAny<SpeechAssistantPressedEvent>(),
                DispatchMode.Enqueue,
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        settingsWorkflow.Verify(
            w => w.SaveSelectedLanguageAsync(VoiceInterfaceModelCatalog.DefaultLanguage, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleSpeechCapturePressAsync_WhenNotStarted_ThrowsSpeechAssistantNotStartedException()
    {
        var context = SpeechAssistantServiceTestSetup.CreateContext(
            new UserLanguageState(),
            Mock.Of<IUserLanguageSettingsWorkflow>());

        await using var service = new SpeechAssistantService(context, () => Mock.Of<IDialogHost<SpeechAssistantEvent>>());

        await Assert.ThrowsAsync<SpeechAssistantNotStartedException>(() => service.HandleSpeechCapturePressAsync(CancellationToken.None).AsTask());
    }

    private static (
        SpeechAssistantService Service,
        Mock<IDialogHost<SpeechAssistantEvent>> Host,
        Mock<IUserLanguageSettingsWorkflow> SettingsWorkflow) CreateCapturePressService()
    {
        var userLanguageState = new UserLanguageState();
        var settingsWorkflow = SpeechAssistantServiceTestSetup.CreateSettingsWorkflow(
            userLanguageState, VoiceInterfaceModelCatalog.DefaultLanguage);
        var host = SpeechAssistantServiceTestSetup.CreateHostAcceptingLanguageInterrupt();
        host.Setup(h => h.DispatchToActiveAsync(
                It.IsAny<SpeechAssistantPressedEvent>(),
                DispatchMode.Enqueue,
                It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var context = SpeechAssistantServiceTestSetup.CreateContext(userLanguageState, settingsWorkflow.Object);
        return (new SpeechAssistantService(context, () => host.Object), host, settingsWorkflow);
    }
}
