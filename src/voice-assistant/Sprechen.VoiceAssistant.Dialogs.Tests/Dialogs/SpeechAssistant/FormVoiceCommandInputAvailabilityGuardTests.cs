using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandFieldTranscriptBranchTestCollection.Name)]
public sealed class FormVoiceCommandInputAvailabilityGuardTests
{
    [Fact]
    public async Task EvaluateAsync_WhenKeyboardModeIsActive_DescribesTheDenialOnce()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var interpreter = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateInterpreter();
        var owner = new FormVoiceCommandInputAvailabilityGuard(
            new FormVoiceCommandFieldErrorHandlingService(
                telemetry.Object, speechService.Object, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy()));
        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateForInterpretation(telemetry.Object, interpreter);

        // Ablehnungsgrund ermitteln, anschließend Telemetrie und Ansage ausdrücklich auslösen.
        var denial = await owner.EvaluateAsync(turnContext, InputMode.Keyboard, CancellationToken.None);
        Assert.NotNull(denial);
        Assert.Equal(FormVoiceCommandFieldErrorCodes.KeyboardModeActive, denial!.IssueCode);
        Assert.Equal(InputModes.Keyboard, denial.ExpectedInputMode);
        Assert.False(string.IsNullOrWhiteSpace(denial.Prompt));

        await owner.TrackDenialAsync(turnContext, denial);
        await owner.AnnounceDenialAsync(turnContext, denial, CancellationToken.None);

        telemetry.Verify(t => t.TrackFieldAttempt(
            turnContext.Session,
            turnContext.Field.FieldId,
            InputModes.Keyboard,
            false,
            null), Times.Once);
        telemetry.Verify(t => t.TrackConstraintViolation(
            turnContext.Session,
            turnContext.Field.FieldId,
            FormVoiceCommandFieldErrorCodes.KeyboardModeActive,
            SeverityLevels.Warning,
            TelemetryErrorTriggers.UserInput), Times.Once);
        speechService.VerifyAll();
    }
}
