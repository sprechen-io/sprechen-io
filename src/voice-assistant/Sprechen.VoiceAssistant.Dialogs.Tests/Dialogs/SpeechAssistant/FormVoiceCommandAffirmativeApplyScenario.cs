using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldApplyFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldConfirmationCaptureFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandAffirmativeApplyScenario
{
    private readonly Mock<IEvaluationTelemetry> _telemetry = new(MockBehavior.Loose);
    private readonly Mock<IFormVoiceCommandSpeechService> _speechService = CreateSpeechWithAffirmativeConfirmation();
    private readonly Mock<IFormVoiceCommandGlobalCommandRouter> _router = new(MockBehavior.Strict);
    private readonly Mock<IFormVoiceCommandSubmissionService> _submissionService = new(MockBehavior.Strict);
    private readonly Mock<IFormDialogRuntime> _interpreter;
    private readonly FormVoiceCommandFieldApplyService _service;
    private readonly FormVoiceCommandFieldTurnContext _turn;
    private readonly string _transcript;

    internal FormVoiceCommandAffirmativeApplyScenario(string sessionId, string transcript)
    {
        _transcript = transcript;
        _service = CreateService(_telemetry.Object, _speechService.Object, _router.Object, _submissionService.Object);

        var context = CreateContext(CreateMinimalContract(), new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
        var session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "app/current");
        _interpreter = CreateCapturedValueInterpreter(transcript, MockBehavior.Strict);
        _interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
        _interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);

        var stateTracker = new FormVoiceCommandStateTracker(_telemetry.Object, session);
        PrepareTrackerForApply(stateTracker, field.FieldGroupId);
        _turn = FormVoiceCommandFieldTurnContextTestExtensions.CreateApplyTurnContext(
            context, _interpreter.Object, field, session, stateTracker);
    }

    internal FormVoiceCommandStateTracker StateTracker => _turn.StateTracker;

    internal Task<FormVoiceCommandFieldHandlingResult> ApplyAsync(int? sttConfidencePercent)
        => _service.ApplyCapturedTranscriptAsync(
            _turn,
            expectedInputMode: InputMode.Voice,
            transcriptForApply: _transcript,
            sttConfidencePercent,
            CancellationToken.None);

    internal void VerifyContinuedWithFieldAttempt()
    {
        _telemetry.Verify(t => t.TrackFieldAttempt(_turn.Session, _turn.Field.FieldId, InputModes.Voice, true, null), Times.Once);
        _interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Once);
        _interpreter.VerifyAll();
        _speechService.VerifyAll();
        _router.VerifyNoOtherCalls();
        _submissionService.VerifyNoOtherCalls();
    }

    internal void VerifyAppliedAndMovedFocusOnce()
    {
        _interpreter.Verify(i => i.TryApplyTranscriptAsync(_transcript), Times.Once);
        _interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Once);
    }
}
