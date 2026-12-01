using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldErrorHandlingServiceTests))]
public sealed class FormVoiceCommandFieldErrorRecoveryTests
{
    private readonly Mock<IEvaluationTelemetry> _telemetry = new(MockBehavior.Loose);
    private readonly Mock<IFormVoiceCommandSpeechService> _speechService = new(MockBehavior.Strict);

    [Theory]
    [InlineData(FormVoiceCommandFieldErrorCodes.LowSttConfidence)]
    [InlineData(FormVoiceCommandFieldErrorCodes.UnrecognizedInput)]
    [InlineData(FormVoiceCommandFieldErrorCodes.UnknownCommand)]
    public async Task HandlePromptedFailureAsync_GenuineRecognitionFailure_ArmsStructuralTeachingReteach(string issueCode)
    {
        var failure = await HandlePromptedFailureAsync(issueCode, TelemetryErrorTriggers.SystemRecognition);

        Assert.True(failure.StateTracker.ConsumeStructuralTeachingReteach(failure.Field.FieldId));
        _speechService.VerifyAll();
    }

    [Theory]
    [InlineData(FormVoiceCommandFieldErrorCodes.KeyboardModeActive)]
    [InlineData(FormVoiceCommandFieldErrorCodes.VoiceInputForbidden)]
    public async Task HandlePromptedFailureAsync_PolicyBlock_DoesNotArmStructuralTeachingReteach(string issueCode)
    {
        var failure = await HandlePromptedFailureAsync(issueCode, TelemetryErrorTriggers.UserInput);

        Assert.False(failure.StateTracker.ConsumeStructuralTeachingReteach(failure.Field.FieldId));
        _speechService.VerifyAll();
    }

    [Fact]
    public async Task HandleCaptureFailureAsync_NoInput_DoesNotArmStructuralTeachingReteach()
    {
        var failure = new FieldErrorHandlingFixture("session-no-input", _telemetry.Object, _speechService.Object);
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();

        failure.BeginListening();

        await failure.HandleVoiceCaptureFailureAsync(
            FormVoiceCommandFieldErrorCodes.NoInput, autoHelp);

        Assert.False(failure.StateTracker.ConsumeStructuralTeachingReteach(failure.Field.FieldId));
        _speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleValidationViolationAsync_DoesNotArmStructuralTeachingReteach()
    {
        var failure = new FieldErrorHandlingFixture("session-validation", _telemetry.Object, _speechService.Object);
        var context = FieldErrorHandlingFixture.CreateContext();
        const string violationPrompt = "Das Format ist ungültig.";

        _speechService
            .Setup(s => s.SpeakSafeAsync(violationPrompt, context.IsoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        failure.BeginValidation();

        await failure.Service.HandleValidationViolationAsync(
            failure.CreateValidationTurnContext(context),
            "form.invalid",
            violationPrompt,
            CancellationToken.None);

        Assert.False(failure.StateTracker.ConsumeStructuralTeachingReteach(failure.Field.FieldId));
        _speechService.VerifyAll();
    }

    private async Task<FieldErrorHandlingFixture> HandlePromptedFailureAsync(string issueCode, string trigger)
    {
        var failure = new FieldErrorHandlingFixture($"session-{issueCode}", _telemetry.Object, _speechService.Object);
        var context = FieldErrorHandlingFixture.CreateContext();
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();
        const string prompt = "Bitte wiederholen.";

        _speechService
            .Setup(s => s.SpeakSafeAsync(prompt, context.IsoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        failure.BeginInterpretation();

        await failure.Service.HandlePromptedFailureAsync(
            failure.CreateTurnContext(context, autoHelp), issueCode, prompt, trigger, CancellationToken.None);
        return failure;
    }
}
