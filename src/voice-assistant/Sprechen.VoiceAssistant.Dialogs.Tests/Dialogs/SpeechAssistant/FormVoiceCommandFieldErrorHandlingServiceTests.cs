using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldErrorHandlingServiceTests))]
public sealed class FormVoiceCommandFieldErrorHandlingServiceTests
{
    [Fact]
    public async Task HandleCaptureFailureAsync_TracksTelemetryAndReturnsContinue()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var failure = new FieldErrorHandlingFixture("session-1", telemetry.Object, speechService.Object);
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();

        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Prompting));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Listening));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Prompting));
        telemetry.Setup(t => t.TrackFieldAttempt(failure.Session, failure.Field.FieldId, InputModes.Voice, false, null));
        telemetry.Setup(t => t.TrackConstraintViolation(failure.Session, failure.Field.FieldId, FormVoiceCommandFieldErrorCodes.NoInput, SeverityLevels.Warning, TelemetryErrorTriggers.SystemRecognition));
        telemetry.Setup(t => t.TrackRepairAttempt(failure.Session, failure.Field.FieldId, FormVoiceCommandFieldErrorCodes.NoInput));

        failure.BeginListening();

        var result = await failure.HandleVoiceCaptureFailureAsync(
            FormVoiceCommandFieldErrorCodes.NoInput, autoHelp);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.VerifyAll();
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandlePromptedFailureAsync_TracksStateAndSpeaksPrompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var failure = new FieldErrorHandlingFixture("session-2", telemetry.Object, speechService.Object);
        var context = FieldErrorHandlingFixture.CreateContext();
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();
        const string prompt = "Bitte wiederholen.";

        telemetry.Setup(t => t.TrackFieldAttempt(failure.Session, failure.Field.FieldId, InputModes.Keyboard, false, null));
        telemetry.Setup(t => t.TrackConstraintViolation(failure.Session, failure.Field.FieldId, FormVoiceCommandFieldErrorCodes.KeyboardModeActive, SeverityLevels.Warning, TelemetryErrorTriggers.UserInput));
        telemetry.Setup(t => t.TrackRepairAttempt(failure.Session, failure.Field.FieldId, FormVoiceCommandFieldErrorCodes.KeyboardModeActive));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Prompting));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Listening));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Interpreting));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.ErrorPrompt));
        speechService.Setup(s => s.SpeakSafeAsync(prompt, context.IsoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        failure.BeginInterpretation();

        var result = await failure.Service.HandlePromptedFailureAsync(
            context,
            failure.Session,
            failure.Field,
            failure.StateTracker,
            autoHelp,
            FormVoiceCommandFieldErrorCodes.KeyboardModeActive,
            prompt,
            TelemetryErrorTriggers.UserInput,
            CancellationToken.None,
            trackFieldAttempt: true,
            expectedInputMode: InputModes.Keyboard);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.VerifyAll();
        speechService.VerifyAll();
    }
}
