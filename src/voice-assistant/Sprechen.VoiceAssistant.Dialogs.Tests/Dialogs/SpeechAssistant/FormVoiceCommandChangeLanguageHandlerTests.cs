using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandChangeLanguageHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenArgumentIsMissing_SpeaksPromptAndReturnsNull()
    {
        var fixture = new FormVoiceCommandChangeLanguageHandlerFixture();
        var speechService = fixture.SpeechService;
        speechService
            .Setup(service => service.SpeakSafeAsync(
                It.Is<string>(text =>
                    text.Contains("Deutsch", StringComparison.Ordinal)
                    && text.Contains("Englisch", StringComparison.Ordinal)),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var telemetry = fixture.Telemetry;
        telemetry
            .Setup(t => t.TrackNavigationError(
                It.IsAny<EvaluationSession>(),
                NavigationErrorCodes.LanguageMissingArgument,
                ConstraintScopes.CrossGroup));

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
        speechService
            .Setup(service => service.SpeakSafeAsync(
                It.Is<string>(text =>
                    text.Contains("Deutsch", StringComparison.Ordinal)
                    && text.Contains("Englisch", StringComparison.Ordinal)),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var telemetry = fixture.Telemetry;
        telemetry
            .Setup(t => t.TrackNavigationError(
                It.IsAny<EvaluationSession>(),
                NavigationErrorCodes.LanguageNotSupported,
                ConstraintScopes.CrossGroup));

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
        speechService
            .Setup(service => service.SpeakSafeAsync(
                It.Is<string>(text => text.Contains("Deutsch", StringComparison.Ordinal)),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var telemetry = fixture.Telemetry;
        telemetry
            .Setup(t => t.TrackNavigationError(
                It.IsAny<EvaluationSession>(),
                NavigationErrorCodes.LanguageAlreadySelected,
                ConstraintScopes.CrossGroup));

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
        speechService
            .Setup(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.Is<string>(text => text.Contains("Englisch", StringComparison.Ordinal)),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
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
        speechService
            .Setup(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.Is<string>(text => text.Contains("Englisch", StringComparison.Ordinal)),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        speechService
            .Setup(service => service.SpeakSafeAsync(
                It.Is<string>(text => string.Equals(text, expectedHint, StringComparison.Ordinal)),
                "en",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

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
        speechService
            .Setup(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.Is<string>(text => text.Contains("Englisch", StringComparison.Ordinal)),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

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
