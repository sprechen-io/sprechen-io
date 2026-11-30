using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandInputModeHandlerTests
{
    private const string SpellingFeedback = "Buchstabiermodus aktiv. Nutzen Sie am besten die Buchstabiertafel, zum Beispiel Anton, Berta, Dora. Sagen Sie zurück, um das letzte Zeichen zu löschen, wiederholen, um das Erfasste zu hören, oder fertig, wenn der Wert vollständig ist.";
    private const string VoiceFeedback = "Normale Spracheingabe aktiv.";
    private const string BooleanValueType = """{"kind":"boolean"}""";

    [Fact]
    public async Task HandleAsync_WhenSpellingCommand_SetsSpellingModeAndSpeaksFeedback()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(
            InputModes.Voice, InputModes.Spelling, SpellingFeedback);

        var context = fixture.CreateContext(GlobalCommandIds.InputModeSpelling);

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Spelling, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        fixture.VerifyModeChange();
    }

    [Fact]
    public async Task HandleAsync_WhenVoiceCommand_SetsVoiceModeAndSpeaksFeedback()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(
            InputModes.Spelling, InputModes.Voice, VoiceFeedback);

        var context = fixture.CreateContext(GlobalCommandIds.InputModeVoice);
        Assert.True(await context.Interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Spelling));

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        fixture.VerifyModeChange();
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
        speechService.ExpectFeedback("de", "Stille Eingabe ist für dieses Feld nicht verfügbar.");

        var context = fixture.CreateContext(GlobalCommandIds.InputModeKeyboard, BooleanValueType);

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        speechService.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenDigitsCommand_SetsDigitsModeAndSpeaksFeedback()
    {
        // Der Formathinweis phone macht den Ziffernmodus für dieses Textfeld verfügbar.
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(
            InputModes.Voice, InputModes.Digits, "Ziffernmodus aktiv.");

        var context = fixture.CreateContext(GlobalCommandIds.InputModeDigits, """{"kind":"string","formatHint":"phone"}""");

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Digits, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        fixture.VerifyModeChange();
    }

    [Fact]
    public async Task HandleAsync_WhenLiteralCommand_SetsLiteralModeAndSpeaksFeedback()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(
            InputModes.Voice, InputModes.Literal, "W\u00f6rtlichmodus aktiv.");

        var context = fixture.CreateContext(GlobalCommandIds.InputModeLiteral);

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Literal, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        fixture.VerifyModeChange();
    }

    [Fact]
    public async Task HandleAsync_WhenLiteralOffCommand_SetsVoiceModeAndSpeaksFeedback()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(
            InputModes.Literal, InputModes.Voice, VoiceFeedback);

        var context = fixture.CreateContext(GlobalCommandIds.InputModeLiteralOff);
        Assert.True(await context.Interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Literal));

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        fixture.VerifyModeChange();
    }

    [Fact]
    public async Task HandleAsync_WhenSpellingCommandOnSensitiveField_SetsSpellingModeWithoutAQuestion()
    {
        var fixture = FormVoiceCommandInputModeHandlerFixture.ForModeChange(
            InputModes.Voice, InputModes.Spelling, SpellingFeedback);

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
        fixture.VerifyModeChange();
    }

    // Ein für das Wahrheitswertfeld ungeeigneter Modus darf weder gesetzt noch als Moduswechsel erfasst werden.
    [Fact]
    public Task HandleAsync_WhenSpellingCommandTargetsBooleanField_DoesNotChangeModeOrTrackIt()
        => AssertModeChangeUnsupportedOnBooleanFieldAsync(GlobalCommandIds.InputModeSpelling);

    [Fact]
    public Task HandleAsync_WhenDigitsCommandTargetsBooleanField_DoesNotChangeModeOrTrackIt()
        => AssertModeChangeUnsupportedOnBooleanFieldAsync(GlobalCommandIds.InputModeDigits);

    private static async Task AssertModeChangeUnsupportedOnBooleanFieldAsync(string commandId)
    {
        var fixture = new FormVoiceCommandInputModeHandlerFixture(
            telemetryBehavior: MockBehavior.Loose, speechBehavior: MockBehavior.Loose);
        var context = fixture.CreateContext(commandId, BooleanValueType);

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(InputMode.Voice, (await context.Interpreter.GetFocusedFieldAsync()).InputMode);
        fixture.Telemetry.Verify(
            t => t.TrackInputModeChanged(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
    }
}
