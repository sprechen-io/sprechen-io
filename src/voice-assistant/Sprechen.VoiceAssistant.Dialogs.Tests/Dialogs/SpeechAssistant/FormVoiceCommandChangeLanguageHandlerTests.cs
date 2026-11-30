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

    [Fact]
    public async Task HandleAsync_WhenArgumentIsMissing_SpeaksPromptAndReturnsNull()
    {
        var fixture = new FormVoiceCommandChangeLanguageHandlerFixture();
        var speechService = fixture.SpeechService;
        speechService.ExpectFeedback("de", LanguageChoicesPrompt);

        var telemetry = fixture.Telemetry;
        telemetry.ExpectCrossGroupNavigationError(NavigationErrorCodes.LanguageMissingArgument);

        var result = await fixture.Handler.HandleAsync(fixture.CreateContext(argument: null), CancellationToken.None);

        Assert.Null(result);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenArgumentIsUnsupported_SpeaksPromptAndReturnsNull()
    {
        var fixture = new FormVoiceCommandChangeLanguageHandlerFixture();
        var speechService = fixture.SpeechService;
        speechService.ExpectFeedback("de", LanguageChoicesPrompt);

        var telemetry = fixture.Telemetry;
        telemetry.ExpectCrossGroupNavigationError(NavigationErrorCodes.LanguageNotSupported);

        var result = await fixture.Handler.HandleAsync(fixture.CreateContext(argument: "klingon"), CancellationToken.None);

        Assert.Null(result);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenLanguageIsAlreadySelected_SpeaksPromptAndReturnsNull()
    {
        var fixture = new FormVoiceCommandChangeLanguageHandlerFixture();
        var speechService = fixture.SpeechService;
        speechService.ExpectFeedback("de", text => text.Contains("Deutsch", StringComparison.Ordinal));

        var telemetry = fixture.Telemetry;
        telemetry.ExpectCrossGroupNavigationError(NavigationErrorCodes.LanguageAlreadySelected);

        var result = await fixture.Handler.HandleAsync(fixture.CreateContext(argument: "auf deutsch"), CancellationToken.None);

        Assert.Null(result);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenLanguageIsConfirmed_ReturnsLanguageChangeResult()
    {
        var fixture = new FormVoiceCommandChangeLanguageHandlerFixture();
        var speechService = fixture.SpeechService;
        speechService.ExpectConfirmation("de", EnglishConfirmationPrompt, answer: true);
        speechService
            .Setup(service => service.SpeakSafeAsync(
                It.IsAny<string>(),
                "en",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var telemetry = fixture.Telemetry;
        var result = await fixture.Handler.HandleAsync(fixture.CreateContext(argument: "to english"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(VoiceCommandNavigationKind.ChangeLanguage, result.Navigation);
        Assert.Equal("en", result.NavigationLanguageIsoCode);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);
        speechService.VerifyAll();
        telemetry.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_WhenConfirmed_SpeaksTargetLanguageWakeWordHint()
    {
        var expectedHint = FormDialogFlowPromptTextResolver.GetWakeWordHintPrompt("en");

        var fixture = new FormVoiceCommandChangeLanguageHandlerFixture();
        var speechService = fixture.SpeechService;
        speechService.ExpectConfirmation("de", EnglishConfirmationPrompt, answer: true);
        speechService.ExpectFeedback("en", text => string.Equals(text, expectedHint, StringComparison.Ordinal));

        var telemetry = fixture.Telemetry;
        var result = await fixture.Handler.HandleAsync(fixture.CreateContext(argument: "to english"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("en", result.NavigationLanguageIsoCode);
        speechService.Verify(
            service => service.SpeakSafeAsync(
                It.Is<string>(text => string.Equals(text, expectedHint, StringComparison.Ordinal)),
                "en",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        telemetry.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_WhenDeclined_DoesNotSpeakWakeWordHintAndReturnsNull()
    {
        var fixture = new FormVoiceCommandChangeLanguageHandlerFixture();
        var speechService = fixture.SpeechService;
        speechService.ExpectConfirmation("de", EnglishConfirmationPrompt, answer: false);

        var telemetry = fixture.Telemetry;
        var result = await fixture.Handler.HandleAsync(fixture.CreateContext(argument: "to english"), CancellationToken.None);

        Assert.Null(result);
        speechService.Verify(
            service => service.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        telemetry.VerifyNoOtherCalls();
    }
}
