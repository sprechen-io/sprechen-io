using Moq;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantServiceTestCollection))]
public sealed class SpeechAssistantServiceTests
{
    [Fact]
    public async Task StartAsync_WhenUserLanguageAlreadySelected_DispatchesLanguageSelectedInterrupt()
    {
        var (assistant, host, settingsWorkflow) = CreateStartupServiceWithSelectedLanguage("de");
        await using var service = assistant;

        await service.StartAsync(CancellationToken.None);

        host.VerifyAll();
        settingsWorkflow.Verify(
            w => w.SaveSelectedLanguageAsync("de", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StartAsync_WhenUserLanguageMissing_UsesModeledDefaultLanguage()
    {
        var userLanguageState = new UserLanguageState();
        var defaultLanguage = VoiceInterfaceModelCatalog.DefaultLanguage;
        var (assistant, host, settingsWorkflow) = CreateStartupService(userLanguageState, defaultLanguage);
        await using var service = assistant;

        await service.StartAsync(CancellationToken.None);

        Assert.Equal(defaultLanguage, userLanguageState.SelectedIsoCode);
        host.VerifyAll();
        settingsWorkflow.Verify(
            w => w.SaveSelectedLanguageAsync(defaultLanguage, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StartAsync_WhenCalledTwice_DoesNotRecreateHost()
    {
        var (assistant, host, settingsWorkflow) = CreateStartupServiceWithSelectedLanguage("de");
        await using var service = assistant;

        await service.StartAsync(CancellationToken.None);
        await service.StartAsync(CancellationToken.None);

        host.Verify(h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()), Times.Once);
        host.Verify(
            h => h.DispatchToActiveAsync(
                It.Is<SpeechAssistantLanguageSelectedEvent>(evt => evt.NormalizedIsoCode == "de"),
                DispatchMode.Interrupt,
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        settingsWorkflow.Verify(
            w => w.SaveSelectedLanguageAsync("de", It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    private static (
        SpeechAssistantService Service,
        Mock<IDialogHost<SpeechAssistantEvent>> Host,
        Mock<IUserLanguageSettingsWorkflow> SettingsWorkflow) CreateStartupServiceWithSelectedLanguage(string isoCode)
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode(isoCode);
        return CreateStartupService(userLanguageState, isoCode);
    }

    private static (
        SpeechAssistantService Service,
        Mock<IDialogHost<SpeechAssistantEvent>> Host,
        Mock<IUserLanguageSettingsWorkflow> SettingsWorkflow) CreateStartupService(
            UserLanguageState userLanguageState,
            string expectedLanguage)
    {
        var settingsWorkflow = SpeechAssistantServiceTestSetup.CreateSettingsWorkflow(userLanguageState, expectedLanguage);

        var host = new Mock<IDialogHost<SpeechAssistantEvent>>(MockBehavior.Strict);
        host.Setup(h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        host.Setup(h => h.DispatchToActiveAsync(
                It.Is<SpeechAssistantLanguageSelectedEvent>(evt => evt.NormalizedIsoCode == expectedLanguage),
                DispatchMode.Interrupt,
                It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var context = SpeechAssistantServiceTestSetup.CreateContext(userLanguageState, settingsWorkflow.Object);
        return (new SpeechAssistantService(context, () => host.Object), host, settingsWorkflow);
    }
}

[CollectionDefinition(nameof(SpeechAssistantServiceTestCollection))]
public sealed class SpeechAssistantServiceTestCollection
{
}
