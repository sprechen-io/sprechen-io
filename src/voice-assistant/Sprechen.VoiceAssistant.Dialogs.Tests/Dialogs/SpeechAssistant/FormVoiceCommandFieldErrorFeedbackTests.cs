using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldErrorHandlingServiceTests))]
public sealed class FormVoiceCommandFieldErrorFeedbackTests
{
    [Fact]
    public async Task HandleManualCorrectionRequestedAsync_TracksRepairAndSpeaksCorrectionPrompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var failure = new FieldErrorHandlingFixture("session-3", telemetry.Object, speechService.Object);
        var context = FieldErrorHandlingFixture.CreateContext();

        telemetry.Setup(t => t.TrackRepairAttempt(failure.Session, failure.Field.FieldId, FormVoiceCommandFieldErrorCodes.ManualCorrection));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Prompting));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Listening));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Interpreting));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Prompting));
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), context.IsoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        failure.BeginInterpretation();

        var result = await failure.Service.HandleManualCorrectionRequestedAsync(
            context,
            failure.Session,
            failure.Field,
            failure.StateTracker,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.VerifyAll();
        speechService.VerifyAll();
    }

    [Fact]
    public async Task HandleValidationViolationAsync_TracksRepairAndSpeaksViolationPrompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var failure = new FieldErrorHandlingFixture("session-4", telemetry.Object, speechService.Object);
        var context = FieldErrorHandlingFixture.CreateContext();
        const string violationPrompt = "Das Format ist ungültig.";

        telemetry.Setup(t => t.TrackRepairAttempt(failure.Session, failure.Field.FieldId, "form.invalid"));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Prompting));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Listening));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Interpreting));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.Validating));
        telemetry.Setup(t => t.TrackStateEntry(failure.Session, DialogStates.ErrorPrompt));
        speechService
            .Setup(s => s.SpeakSafeAsync(violationPrompt, context.IsoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        failure.BeginValidation();

        var result = await failure.Service.HandleValidationViolationAsync(
            context,
            failure.Session,
            failure.Field,
            failure.StateTracker,
            "form.invalid",
            violationPrompt,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.VerifyAll();
        speechService.VerifyAll();
    }

    [Fact]
    public async Task HandleCaptureFailureAsync_Manner_ReVoicesTheCurrentFieldAnnouncementOnceWithTheLeadInMarker()
    {
        var telemetry = new Mock<IEvaluationTelemetry>();
        var speechService = new RecordingSpeechService();
        var failure = new FieldErrorHandlingFixture("session-replay", telemetry.Object, speechService);
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();
        failure.BeginListening();

        // Der Test hinterlegt eine wiederholbare Ansage für diesen Felddurchgang.
        failure.ReplayBuffer.BeginFieldTurn(failure.Field.FieldId);
        failure.ReplayBuffer.Record("Das Datum muss in der Vergangenheit liegen.");

        await failure.HandleVoiceCaptureFailureAsync(
            FormVoiceCommandFieldErrorCodes.NoSpeechDetected, autoHelp, autoReplayEligible: true);

        var replay = Assert.Single(speechService.ReplayCalls);
        Assert.Equal("Noch einmal. Das Datum muss in der Vergangenheit liegen.", replay.Text);
        Assert.Equal("de", replay.IsoCode);
        // Nach der Wiederholung ist die gespeicherte Ansage verbraucht.
        Assert.Null(failure.ReplayBuffer.CurrentFieldTurnAnnouncement);
    }

    [Fact]
    public async Task HandleCaptureFailureAsync_Quantity_DoesNotStackASecondReVoiceOnTheNextSilence()
    {
        var telemetry = new Mock<IEvaluationTelemetry>();
        var speechService = new RecordingSpeechService();
        var failure = new FieldErrorHandlingFixture("session-cap", telemetry.Object, speechService);
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();
        failure.BeginListening();
        failure.ReplayBuffer.BeginFieldTurn(failure.Field.FieldId);
        failure.ReplayBuffer.Record("Bitte geben Sie eine gueltige E-Mail an.");

        await failure.HandleVoiceCaptureFailureAsync(
            FormVoiceCommandFieldErrorCodes.NoSpeechDetected, autoHelp, autoReplayEligible: true);
        await failure.HandleVoiceCaptureFailureAsync(
            FormVoiceCommandFieldErrorCodes.NoSpeechDetected, autoHelp, autoReplayEligible: true);

        Assert.Single(speechService.ReplayCalls);
    }

    [Fact]
    public async Task HandleCaptureFailureAsync_DeadInputTerminal_DoesNotReVoice()
    {
        var telemetry = new Mock<IEvaluationTelemetry>();
        var speechService = new RecordingSpeechService();
        var failure = new FieldErrorHandlingFixture("session-deadmic", telemetry.Object, speechService);
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();
        failure.BeginListening();
        failure.ReplayBuffer.BeginFieldTurn(failure.Field.FieldId);
        failure.ReplayBuffer.Record("Das Datum muss in der Vergangenheit liegen.");

        // Bei NoInput ohne Freigabe zur automatischen Wiederholung bleibt die Ansage aus.
        await failure.HandleVoiceCaptureFailureAsync(
            FormVoiceCommandFieldErrorCodes.NoInput, autoHelp, autoReplayEligible: false);

        Assert.Empty(speechService.ReplayCalls);
    }

    [Fact]
    public async Task HandleCaptureFailureAsync_WhenNoFreshAnnouncement_DoesNothingBeyondTheExistingPath()
    {
        var telemetry = new Mock<IEvaluationTelemetry>();
        var speechService = new RecordingSpeechService();
        var failure = new FieldErrorHandlingFixture("session-none", telemetry.Object, speechService);
        var autoHelp = FieldErrorHandlingFixture.CreateAutoHelpTracker();
        failure.BeginListening();

        // Für diesen Felddurchgang ist keine wiederholbare Ansage gespeichert.
        failure.ReplayBuffer.BeginFieldTurn(failure.Field.FieldId);

        await failure.HandleVoiceCaptureFailureAsync(
            FormVoiceCommandFieldErrorCodes.NoSpeechDetected, autoHelp, autoReplayEligible: true);

        Assert.Empty(speechService.ReplayCalls);
    }
}
