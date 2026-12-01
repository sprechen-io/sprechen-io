using System.Linq.Expressions;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandChangeLanguageHandlerTests
{
    private static readonly Expression<Func<string, bool>> LanguageChoicesPrompt = text =>
        text.Contains("Deutsch", StringComparison.Ordinal)
        && text.Contains("Englisch", StringComparison.Ordinal);

    private static readonly Expression<Func<string, bool>> EnglishConfirmationPrompt = text =>
        text.Contains("Englisch", StringComparison.Ordinal);

    private readonly FormVoiceCommandPreferenceHandlerFixture fixture = new();
    private readonly FormVoiceCommandChangeLanguageHandler handler;

    public FormVoiceCommandChangeLanguageHandlerTests()
    {
        handler = new FormVoiceCommandChangeLanguageHandler(
            fixture.Telemetry.Object,
            CatalogIntentParserFixtures.LanguageTargets,
            fixture.SpeechService.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenArgumentIsMissing_SpeaksPromptAndReturnsNull()
    {
        fixture.ExpectErrorFeedback("de", LanguageChoicesPrompt, NavigationErrorCodes.LanguageMissingArgument);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreateLanguage(argument: null), CancellationToken.None);

        Assert.Null(result);
        fixture.VerifyErrorFeedback();
    }

    [Fact]
    public async Task HandleAsync_WhenArgumentIsUnsupported_SpeaksPromptAndReturnsNull()
    {
        fixture.ExpectErrorFeedback("de", LanguageChoicesPrompt, NavigationErrorCodes.LanguageNotSupported);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreateLanguage(argument: "klingon"), CancellationToken.None);

        Assert.Null(result);
        fixture.VerifyErrorFeedback();
    }

    [Fact]
    public async Task HandleAsync_WhenLanguageIsAlreadySelected_SpeaksPromptAndReturnsNull()
    {
        fixture.ExpectErrorFeedback(
            "de", text => text.Contains("Deutsch", StringComparison.Ordinal), NavigationErrorCodes.LanguageAlreadySelected);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreateLanguage(argument: "auf deutsch"), CancellationToken.None);

        Assert.Null(result);
        fixture.VerifyErrorFeedback();
    }

    [Fact]
    public async Task HandleAsync_WhenLanguageIsConfirmed_ReturnsLanguageChangeResult()
    {
        fixture.SpeechService.ExpectConfirmation("de", EnglishConfirmationPrompt, answer: true);
        fixture.SpeechService
            .Setup(service => service.SpeakSafeAsync(
                It.IsAny<string>(),
                "en",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreateLanguage(argument: "to english"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(VoiceCommandNavigationKind.ChangeLanguage, result.Navigation);
        Assert.Equal("en", result.NavigationLanguageIsoCode);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);
        fixture.SpeechService.VerifyAll();
        fixture.Telemetry.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_WhenConfirmed_SpeaksTargetLanguageWakeWordHint()
    {
        var expectedHint = FormDialogFlowPromptTextResolver.GetWakeWordHintPrompt("en");

        fixture.SpeechService.ExpectConfirmation("de", EnglishConfirmationPrompt, answer: true);
        fixture.SpeechService.ExpectFeedback("en", text => string.Equals(text, expectedHint, StringComparison.Ordinal));

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreateLanguage(argument: "to english"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("en", result.NavigationLanguageIsoCode);
        fixture.SpeechService.Verify(
            service => service.SpeakSafeAsync(
                It.Is<string>(text => string.Equals(text, expectedHint, StringComparison.Ordinal)),
                "en",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        fixture.Telemetry.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_WhenDeclined_DoesNotSpeakWakeWordHintAndReturnsNull()
    {
        fixture.SpeechService.ExpectConfirmation("de", EnglishConfirmationPrompt, answer: false);

        var result = await handler.HandleAsync(
            FormVoiceCommandPreferenceContextFixture.CreateLanguage(argument: "to english"), CancellationToken.None);

        Assert.Null(result);
        fixture.SpeechService.Verify(
            service => service.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        fixture.Telemetry.VerifyNoOtherCalls();
    }
}
