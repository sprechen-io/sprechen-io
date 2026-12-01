using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantServiceTestCollection))]
public sealed class SpeechAssistantServiceWakeWordIntroTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(PolitenessLevel.Formal)]
    [InlineData(PolitenessLevel.Informal)]
    public async Task StartAsync_OnFirstActivation_SpeaksWakeWordIntroOnceTeachingTheWakeWordInTheSelectedRegister(
        PolitenessLevel? selectedPolitenessLevel)
    {
        var (assistant, textToSpeech) = CreateWakeWordIntroService(selectedPolitenessLevel);
        await using var service = assistant;

        // Ohne Auswahl gilt die formale Anrede; eine ausdrückliche Wahl muss die Einführung des Aktivierungsworts erreichen.
        var effectivePolitenessLevel = selectedPolitenessLevel ?? PolitenessLevel.Formal;
        var expectedIntro = FormDialogFlowPromptTextResolver.GetSessionWakeWordIntroPrompt("de", effectivePolitenessLevel);

        await service.StartAsync(CancellationToken.None);

        Assert.Contains("Okay Alex", expectedIntro, StringComparison.Ordinal);
        if (effectivePolitenessLevel == PolitenessLevel.Informal)
        {
            Assert.NotEqual(
                FormDialogFlowPromptTextResolver.GetSessionWakeWordIntroPrompt("de", PolitenessLevel.Formal),
                expectedIntro);
        }

        textToSpeech.Verify(
            p => p.SpeakAsync(expectedIntro, "de", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(PolitenessLevel.Formal)]
    [InlineData(PolitenessLevel.Informal)]
    public async Task StartAsync_WhenCalledTwice_SpeaksWakeWordIntroOnlyOnce(PolitenessLevel selectedPolitenessLevel)
    {
        var (assistant, textToSpeech) = CreateWakeWordIntroService(selectedPolitenessLevel);
        await using var service = assistant;

        var expectedIntro = FormDialogFlowPromptTextResolver.GetSessionWakeWordIntroPrompt("de", selectedPolitenessLevel);
        var expectedRepeatHint = FormDialogFlowPromptTextResolver.GetSessionRepeatHintPrompt("de", selectedPolitenessLevel);

        await service.StartAsync(CancellationToken.None);
        await service.StartAsync(CancellationToken.None);

        // Beide Einführungssätze dürfen über zwei Aktivierungen hinweg nur einmal je Sitzung angefordert werden.
        Assert.Contains("Okay Alex", expectedRepeatHint, StringComparison.Ordinal);
        textToSpeech.Verify(
            p => p.SpeakAsync(expectedIntro, "de", It.IsAny<CancellationToken>()),
            Times.Once);
        textToSpeech.Verify(
            p => p.SpeakAsync(expectedRepeatHint, "de", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StartAsync_WhenWakeWordIntroPlaybackFails_PropagatesAndRetriesOnNextStart()
    {
        var userLanguageState = CreateWakeWordIntroLanguageState(PolitenessLevel.Formal);
        var settingsWorkflow = SpeechAssistantServiceTestSetup.CreateSettingsWorkflow(userLanguageState, "de");
        var host = SpeechAssistantServiceTestSetup.CreateHostAcceptingLanguageInterrupt();

        var playbackFailure = new SpeechErrorException(SpeechErrorCode.ProviderFailure, "output graph unavailable");
        var introPrompt = FormDialogFlowPromptTextResolver.GetSessionWakeWordIntroPrompt("de", PolitenessLevel.Formal);
        var textToSpeech = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);

        // Der Fehler ist an den Einführungstext gebunden, nicht an den ersten Aufruf.
        // Sonst würde die vorangestellte Sprachfrage mit anderer Fehlerbehandlung das Testziel verschieben.
        textToSpeech
            .Setup(p => p.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        textToSpeech
            .SetupSequence(p => p.SpeakAsync(introPrompt, "de", It.IsAny<CancellationToken>()))
            .ThrowsAsync(playbackFailure)
            .Returns(Task.CompletedTask);

        var context = SpeechAssistantServiceTestSetup.CreateContext(
            userLanguageState, settingsWorkflow.Object, textToSpeech.Object);

        await using var service = new SpeechAssistantService(context, () => host.Object);
        var intro = introPrompt;
        var repeatHint = FormDialogFlowPromptTextResolver.GetSessionRepeatHintPrompt("de", PolitenessLevel.Formal);

        var exception = await Assert.ThrowsAsync<SpeechErrorException>(
            () => service.StartAsync(CancellationToken.None).AsTask());

        // Eine fehlgeschlagene notwendige Einführung darf den Assistenten noch nicht starten.
        // Die nächste Aktivierung muss die Einführung zuerst erneut versuchen.
        host.Verify(
            h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()),
            Times.Never);
        host.Verify(
            h => h.DispatchToActiveAsync(
                It.IsAny<SpeechAssistantLanguageSelectedEvent>(),
                It.IsAny<DispatchMode>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        await service.StartAsync(CancellationToken.None);

        Assert.Same(playbackFailure, exception);
        textToSpeech.Verify(
            p => p.SpeakAsync(intro, "de", It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        textToSpeech.Verify(
            p => p.SpeakAsync(repeatHint, "de", It.IsAny<CancellationToken>()),
            Times.Once);
        host.Verify(
            h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()),
            Times.Once);
        host.Verify(
            h => h.DispatchToActiveAsync(
                It.IsAny<SpeechAssistantLanguageSelectedEvent>(),
                DispatchMode.Interrupt,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static (
        SpeechAssistantService Service,
        Mock<ITextToSpeechPlayer> TextToSpeech) CreateWakeWordIntroService(PolitenessLevel? selectedPolitenessLevel)
    {
        var userLanguageState = CreateWakeWordIntroLanguageState(selectedPolitenessLevel);
        var settingsWorkflow = SpeechAssistantServiceTestSetup.CreateSettingsWorkflow(userLanguageState, "de");
        var host = SpeechAssistantServiceTestSetup.CreateHostAcceptingLanguageInterrupt();

        var textToSpeech = new Mock<ITextToSpeechPlayer>();
        textToSpeech
            .Setup(p => p.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var context = SpeechAssistantServiceTestSetup.CreateContext(
            userLanguageState, settingsWorkflow.Object, textToSpeech.Object);
        return (new SpeechAssistantService(context, () => host.Object), textToSpeech);
    }

    private static UserLanguageState CreateWakeWordIntroLanguageState(PolitenessLevel? selectedPolitenessLevel)
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        userLanguageState.SetSelectedPolitenessLevel(selectedPolitenessLevel);
        return userLanguageState;
    }
}
