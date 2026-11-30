using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldErrorHandlingServiceTests))]
public sealed class FormVoiceCommandFieldErrorRecoveryTests
{
    [Theory]
    [InlineData(FormVoiceCommandFieldErrorCodes.LowSttConfidence)]
    [InlineData(FormVoiceCommandFieldErrorCodes.UnrecognizedInput)]
    [InlineData(FormVoiceCommandFieldErrorCodes.UnknownCommand)]
    public async Task HandlePromptedFailureAsync_GenuineRecognitionFailure_ArmsStructuralTeachingReteach(string issueCode)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var failure = new FieldErrorHandlingFixture($"session-{issueCode}", telemetry.Object, speechService.Object);
        var context = FieldErrorHandlingFixture.CreateContext();
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();
        const string prompt = "Bitte wiederholen.";

        speechService
            .Setup(s => s.SpeakSafeAsync(prompt, context.IsoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        failure.BeginInterpretation();

        await failure.Service.HandlePromptedFailureAsync(
            context,
            failure.Session,
            failure.Field,
            failure.StateTracker,
            autoHelp,
            issueCode,
            prompt,
            TelemetryErrorTriggers.SystemRecognition,
            CancellationToken.None);

        Assert.True(failure.StateTracker.ConsumeStructuralTeachingReteach(failure.Field.FieldId));
        speechService.VerifyAll();
    }

    [Theory]
    [InlineData(FormVoiceCommandFieldErrorCodes.KeyboardModeActive)]
    [InlineData(FormVoiceCommandFieldErrorCodes.VoiceInputForbidden)]
    public async Task HandlePromptedFailureAsync_PolicyBlock_DoesNotArmStructuralTeachingReteach(string issueCode)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var failure = new FieldErrorHandlingFixture($"session-{issueCode}", telemetry.Object, speechService.Object);
        var context = FieldErrorHandlingFixture.CreateContext();
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();
        const string prompt = "Bitte wiederholen.";

        speechService
            .Setup(s => s.SpeakSafeAsync(prompt, context.IsoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        failure.BeginInterpretation();

        await failure.Service.HandlePromptedFailureAsync(
            context,
            failure.Session,
            failure.Field,
            failure.StateTracker,
            autoHelp,
            issueCode,
            prompt,
            TelemetryErrorTriggers.UserInput,
            CancellationToken.None);

        Assert.False(failure.StateTracker.ConsumeStructuralTeachingReteach(failure.Field.FieldId));
        speechService.VerifyAll();
    }

    [Fact]
    public async Task HandleCaptureFailureAsync_NoInput_DoesNotArmStructuralTeachingReteach()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var failure = new FieldErrorHandlingFixture("session-no-input", telemetry.Object, speechService.Object);
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();

        failure.BeginListening();

        await failure.HandleVoiceCaptureFailureAsync(
            FormVoiceCommandFieldErrorCodes.NoInput, autoHelp);

        Assert.False(failure.StateTracker.ConsumeStructuralTeachingReteach(failure.Field.FieldId));
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleValidationViolationAsync_DoesNotArmStructuralTeachingReteach()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var failure = new FieldErrorHandlingFixture("session-validation", telemetry.Object, speechService.Object);
        var context = FieldErrorHandlingFixture.CreateContext();
        const string violationPrompt = "Das Format ist ungültig.";

        speechService
            .Setup(s => s.SpeakSafeAsync(violationPrompt, context.IsoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        failure.BeginValidation();

        await failure.Service.HandleValidationViolationAsync(
            context,
            failure.Session,
            failure.Field,
            failure.StateTracker,
            "form.invalid",
            violationPrompt,
            CancellationToken.None);

        Assert.False(failure.StateTracker.ConsumeStructuralTeachingReteach(failure.Field.FieldId));
        speechService.VerifyAll();
    }
}
