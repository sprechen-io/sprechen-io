using System.Collections.Immutable;
using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed record FormVoiceCommandConfirmationTurnCancelExecutionFixture(
    FormVoiceCommandGlobalCommandExecutionService Service,
    FormVoiceCommandContext Context,
    IFormDialogRuntime Interpreter,
    EvaluationSession Session,
    FormVoiceCommandStateTracker StateTracker,
    Mock<IEvaluationTelemetry> Telemetry,
    Mock<IFormVoiceCommandSpeechService> SpeechService)
{
    internal Task<FormVoiceCommandFieldHandlingResult> ExecuteCancelAsync()
        => Service.ExecuteAsync(
            Context, Interpreter, Session, StateTracker, GlobalCommandIds.Cancel, argument: null, CancellationToken.None);

    internal void VerifySafetyQuestion()
        => SpeechService.Verify(service => service.ConfirmYesNoAsync(
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<string>(),
            "de",
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<CancellationToken>()), Times.Once);

    internal static FormVoiceCommandConfirmationTurnCancelExecutionFixture Create(bool confirmed)
    {
        var telemetry = new Mock<IEvaluationTelemetry>();
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<string>(),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(confirmed);

        var selection = FormVoiceCommandTestForm.CreateSelection();
        var session = new EvaluationSession("session-1", EvaluationChannel.Voice, "app", "app/form");

        var clock = new MutableClock(new DateTimeOffset(2026, 2, 8, 15, 0, 0, TimeSpan.Zero));
        var cancelHandler = new FormVoiceCommandCancelHandler(clock, telemetry.Object, speechService.Object);
        var router = new FormVoiceCommandGlobalCommandRouter([cancelHandler]);
        var service = new FormVoiceCommandGlobalCommandExecutionService(telemetry.Object, router);

        var interpreter = new FormInterpreterRuntimeOwner(
            selection.Contract,
            requestedIsoCode: "de",
            ImmutableDictionary<string, string>.Empty);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);

        var context = new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: "de",
                ApplicationId: "app",
                FormId: "form",
                WakeWordActivationForms: []),
            Selection: selection,
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));

        DriveToFieldConfirmation(stateTracker);
        return new FormVoiceCommandConfirmationTurnCancelExecutionFixture(
            service, context, interpreter, session, stateTracker, telemetry, speechService);
    }

    private static void DriveToFieldConfirmation(FormVoiceCommandStateTracker stateTracker)
    {
        stateTracker.BeginFieldPrompt("main");
        stateTracker.BeginListening();
        stateTracker.BeginInterpretation();
        stateTracker.BeginValidation();
        stateTracker.BeginFieldConfirmation();
    }
}
