using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldConfirmationCaptureFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandAffirmativeApplyScenario
{
    private readonly Mock<IEvaluationTelemetry> _telemetry = new(MockBehavior.Loose);
    private readonly Mock<IFormVoiceCommandSpeechService> _speechService = CreateSpeechWithAffirmativeConfirmation();
    private readonly Mock<IFormDialogRuntime> _interpreter;
    private readonly FormVoiceCommandFieldApplyScenario _apply;
    private readonly FormVoiceCommandFieldTurnContext _turn;
    private readonly string _transcript;

    internal FormVoiceCommandAffirmativeApplyScenario(string sessionId, string transcript)
    {
        _transcript = transcript;
        _apply = new FormVoiceCommandFieldApplyScenario(sessionId, _telemetry.Object, _speechService.Object);

        var context = CreateContext(CreateMinimalContract(), new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
        _interpreter = CreateCapturedValueInterpreter(transcript, MockBehavior.Strict);
        _interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
        _interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);

        _turn = _apply.PrepareTurn(context, _interpreter.Object, field);
    }

    internal FormVoiceCommandStateTracker StateTracker => _turn.StateTracker;

    internal Task<FormVoiceCommandFieldHandlingResult> ApplyAsync(int? sttConfidencePercent)
        => _apply.ApplyAsync(_turn, _transcript, sttConfidencePercent);

    internal void VerifyContinuedWithFieldAttempt()
    {
        _telemetry.Verify(t => t.TrackFieldAttempt(_turn.Session, _turn.Field.FieldId, InputModes.Voice, true, null), Times.Once);
        _interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Once);
        _interpreter.VerifyAll();
        _speechService.VerifyAll();
        _apply.Router.VerifyNoOtherCalls();
        _apply.SubmissionService.VerifyNoOtherCalls();
    }

    internal void VerifyAppliedAndMovedFocusOnce()
    {
        _interpreter.Verify(i => i.TryApplyTranscriptAsync(_transcript), Times.Once);
        _interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Once);
    }
}
