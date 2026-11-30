using System.Collections.Immutable;
using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmationValuePresenterData;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmationValuePresenterFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandConfirmationValuePresenterTests))]
public sealed class FormVoiceCommandConfirmationValuePresenterPrivacyTests
{
    [Fact]
    public async Task BuildAsync_WhenFullReadbackIsNotAllowed_UsesMaskedReadbackOwner()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateField(InputMode.Voice, speakValueInConfirmation: false),
            capturedValue: "secret",
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.RequiresReadbackOptInAsync("name")).ReturnsAsync(false);
                privacy.Setup(p => p.BuildMaskedReadbackAsync("name", "secret", "de")).ReturnsAsync("maskiert");
            });

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("fallback"),
            CancellationToken.None);

        Assert.Equal("maskiert", result.Value);
        Assert.True(result.IncludesValue);
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task BuildAsync_WhenSensitiveOptInAccepted_PresentsChunkedCodeValue()
    {
        // Bei freigegebenem Vorlesen, aber gesperrter Buchstabierausgabe den
        // Code in Blöcken aufbereiten. Die Zustimmung wird simuliert.
        const string iban = "DE44500105175407324931";
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<string>(),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateField(InputMode.Voice, speakValueInConfirmation: false),
            capturedValue: iban,
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.RequiresReadbackOptInAsync("name")).ReturnsAsync(true);
                privacy.Setup(p => p.CanSpeakValueInConfirmationAsync("name", true)).ReturnsAsync(true);
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(false);
            });

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("fallback"),
            CancellationToken.None);

        Assert.Equal("DE44 5001 0517 5407 3249 31", result.Value);
        Assert.True(result.IncludesValue);
    }

    [Fact]
    public async Task BuildAsync_WhenSensitiveOptInDeclined_PresentsMaskedReadback()
    {
        const string iban = "DE44500105175407324931";
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<string>(),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateField(InputMode.Voice, speakValueInConfirmation: false),
            capturedValue: iban,
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.RequiresReadbackOptInAsync("name")).ReturnsAsync(true);
                privacy.Setup(p => p.BuildMaskedReadbackAsync("name", iban, "de")).ReturnsAsync("maskiert");
            });

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("fallback"),
            CancellationToken.None);

        Assert.Equal("maskiert", result.Value);
        Assert.True(result.IncludesValue);
    }

    [Fact]
    public async Task BuildUnderstoodValueAsync_WhenFieldIsNotClearedForReadback_ReturnsWithoutValueAndSpeaksNothing()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateField(InputMode.Voice, speakValueInConfirmation: false),
            capturedValue: "geheim",
            configurePrivacy: _ => { });

        var result = await presenter.BuildUnderstoodValueAsync(turnContext, "geheim");

        Assert.False(result.IncludesValue);
        Assert.Equal(string.Empty, result.Value);
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task BuildUnderstoodValueAsync_WhenFieldIsClearedForReadback_ReusesPrivacyAwareValueRendering()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateField(InputMode.Digits, speakValueInConfirmation: true),
            capturedValue: "123456",
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);
            });

        var result = await presenter.BuildUnderstoodValueAsync(turnContext, "fallback");

        Assert.Equal("1 2 3 4 5 6", result.Value);
        Assert.True(result.IncludesValue);
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task BuildAsync_WhenEmptySetOnMaskedField_StaysValueFree()
    {
        // Bei gesperrtem Vorlesen bleibt auch eine leere Auswahl ohne Wertangabe
        // in der Bestätigung.
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var options = ImmutableArray.Create(new FormChoiceOption("email", "E-Mail"));
        var turnContext = CreateTurnContext(
            CreateTypedField(ValueTypeKinds.Set, options, speakValueInConfirmation: false),
            capturedValue: string.Empty,
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.RequiresReadbackOptInAsync("name")).ReturnsAsync(false);
            });

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest(string.Empty),
            CancellationToken.None);

        Assert.Equal(string.Empty, result.Value);
        Assert.False(result.IncludesValue);
    }
}
