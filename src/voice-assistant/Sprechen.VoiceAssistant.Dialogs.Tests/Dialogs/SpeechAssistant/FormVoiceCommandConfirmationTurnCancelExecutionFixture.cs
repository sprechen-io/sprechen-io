using System.Collections.Immutable;
using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandCancelTestContext;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandConfirmationTurnCancelExecutionFixture
{
    private readonly FormVoiceCommandGlobalCommandExecutionService _service;
    private readonly FormVoiceCommandContext _context;
    private readonly IFormDialogRuntime _interpreter;
    private readonly FormVoiceCommandStateTracker _stateTracker;
    private readonly Mock<IFormVoiceCommandSpeechService> _speechService = new(MockBehavior.Strict);

    internal FormVoiceCommandConfirmationTurnCancelExecutionFixture(bool confirmed)
    {
        _speechService.Setup(ConfirmInGerman).ReturnsAsync(confirmed);

        var selection = FormVoiceCommandTestForm.CreateSelection();

        var clock = new MutableClock(new DateTimeOffset(2026, 2, 8, 15, 0, 0, TimeSpan.Zero));
        var cancelHandler = new FormVoiceCommandCancelHandler(clock, Telemetry.Object, _speechService.Object);
        var router = new FormVoiceCommandGlobalCommandRouter([cancelHandler]);
        _service = new FormVoiceCommandGlobalCommandExecutionService(Telemetry.Object, router);

        _interpreter = new FormInterpreterRuntimeOwner(
            selection.Contract,
            requestedIsoCode: "de",
            ImmutableDictionary<string, string>.Empty);
        _stateTracker = new FormVoiceCommandStateTracker(Telemetry.Object, Session);

        _context = new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: "de",
                ApplicationId: "app",
                FormId: "form",
                WakeWordActivationForms: []),
            Selection: selection,
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));

        FormVoiceCommandStateTrackerTestFixture.AdvanceToConfirmation(_stateTracker, "main");
    }

    internal EvaluationSession Session { get; } = new("session-1", EvaluationChannel.Voice, "app", "app/form");

    internal Mock<IEvaluationTelemetry> Telemetry { get; } = new();

    internal Task<FormVoiceCommandFieldHandlingResult> ExecuteCancelAsync()
        => _service.ExecuteAsync(
            _context, _interpreter, Session, _stateTracker, GlobalCommandIds.Cancel, argument: null, CancellationToken.None);

    internal void VerifySafetyQuestionAsked()
        => _speechService.Verify(ConfirmInGerman, Times.Once);
}
