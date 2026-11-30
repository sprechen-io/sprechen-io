using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandInputModeHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenSpellingCommand_SetsSpellingModeAndSpeaksFeedback()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(InputModes.Voice, InputModes.Spelling);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;
        speechService
            .Setup(service => service.SpeakSafeAsync("Buchstabiermodus aktiv. Nutzen Sie am besten die Buchstabiertafel, zum Beispiel Anton, Berta, Dora. Sagen Sie zurück, um das letzte Zeichen zu löschen, wiederholen, um das Erfasste zu hören, oder fertig, wenn der Wert vollständig ist.", "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var context = fixture.CreateContext(GlobalCommandIds.InputModeSpelling);

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Spelling, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenVoiceCommand_SetsVoiceModeAndSpeaksFeedback()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(InputModes.Spelling, InputModes.Voice);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;
        speechService
            .Setup(service => service.SpeakSafeAsync("Normale Spracheingabe aktiv.", "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var context = fixture.CreateContext(GlobalCommandIds.InputModeVoice);
        Assert.True(await context.Interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Spelling));

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenKeyboardCommand_ReturnsSilentInputRequestedWithoutOverride()
    {
        var fixture = new FormVoiceCommandInputModeHandlerFixture();
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;
        var context = fixture.CreateContext(GlobalCommandIds.InputModeKeyboard);

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.IsSilentInputRequested);
        Assert.True(result.WasPaused);
        Assert.Equal("name", result.SilentInputEligibility!.FieldId);
        Assert.Equal(SpeechAssistantSilentInputControlKind.Text, result.SilentInputEligibility.ControlKind);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        speechService.VerifyNoOtherCalls();
        telemetry.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_WhenKeyboardCommandTargetsUnsupportedField_SpeaksUnavailableAndContinues()
    {
        var fixture = new FormVoiceCommandInputModeHandlerFixture(telemetryBehavior: MockBehavior.Loose);
        var speechService = fixture.SpeechService;
        speechService
            .Setup(service => service.SpeakSafeAsync(
                "Stille Eingabe ist für dieses Feld nicht verfügbar.",
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var context = fixture.CreateContext(GlobalCommandIds.InputModeKeyboard, """{"kind":"boolean"}""");

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        speechService.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenDigitsCommand_SetsDigitsModeAndSpeaksFeedback()
    {
        // Der Formathinweis phone macht den Ziffernmodus für dieses Textfeld verfügbar.
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(InputModes.Voice, InputModes.Digits);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;
        speechService
            .Setup(service => service.SpeakSafeAsync("Ziffernmodus aktiv.", "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var context = fixture.CreateContext(GlobalCommandIds.InputModeDigits, """{"kind":"string","formatHint":"phone"}""");

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Digits, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenLiteralCommand_SetsLiteralModeAndSpeaksFeedback()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(InputModes.Voice, InputModes.Literal);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;
        speechService
            .Setup(service => service.SpeakSafeAsync("W\u00f6rtlichmodus aktiv.", "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var context = fixture.CreateContext(GlobalCommandIds.InputModeLiteral);

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Literal, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenLiteralOffCommand_SetsVoiceModeAndSpeaksFeedback()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(InputModes.Literal, InputModes.Voice);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;
        speechService
            .Setup(service => service.SpeakSafeAsync("Normale Spracheingabe aktiv.", "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var context = fixture.CreateContext(GlobalCommandIds.InputModeLiteralOff);
        Assert.True(await context.Interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Literal));

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenSpellingCommandOnSensitiveField_SetsSpellingModeWithoutAQuestion()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(InputModes.Voice, InputModes.Spelling);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;
        speechService
            .Setup(service => service.SpeakSafeAsync(
                "Buchstabiermodus aktiv. Nutzen Sie am besten die Buchstabiertafel, zum Beispiel Anton, Berta, Dora. Sagen Sie zurück, um das letzte Zeichen zu löschen, wiederholen, um das Erfasste zu hören, oder fertig, wenn der Wert vollständig ist.",
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var context = fixture.CreateContext(
            GlobalCommandIds.InputModeSpelling,
            """{"kind":"string"}""",
            privacyClass: PrivacyClass.Sensitive,
            sensitiveDataPolicy: new SensitiveDataPolicy
            {
                ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackNever
            });

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Spelling, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    // Ein für das Wahrheitswertfeld ungeeigneter Modus darf weder gesetzt noch als Moduswechsel erfasst werden.
    [Fact]
    public async Task HandleAsync_WhenSpellingCommandTargetsBooleanField_DoesNotChangeModeOrTrackIt()
    {
        var fixture = new FormVoiceCommandInputModeHandlerFixture(
            telemetryBehavior: MockBehavior.Loose, speechBehavior: MockBehavior.Loose);
        var telemetry = fixture.Telemetry;
        var context = fixture.CreateContext(GlobalCommandIds.InputModeSpelling, """{"kind":"boolean"}""");

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        telemetry.Verify(
            t => t.TrackInputModeChanged(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenDigitsCommandTargetsBooleanField_DoesNotChangeModeOrTrackIt()
    {
        var fixture = new FormVoiceCommandInputModeHandlerFixture(
            telemetryBehavior: MockBehavior.Loose, speechBehavior: MockBehavior.Loose);
        var telemetry = fixture.Telemetry;
        var context = fixture.CreateContext(GlobalCommandIds.InputModeDigits, """{"kind":"boolean"}""");

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        telemetry.Verify(
            t => t.TrackInputModeChanged(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
    }
}
