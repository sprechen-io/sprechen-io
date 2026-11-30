using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormDateTimeTeachingSession
{
    private readonly EvaluationSession _session;

    internal FormDateTimeTeachingSession(FormContract contract, string sessionId = "test-session")
    {
        Contract = contract;
        _session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "test-app", "form-1");
        StateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, _session);
    }

    internal FormContract Contract { get; }

    internal FormVoiceCommandStateTracker StateTracker { get; }

    internal Task<string> CaptureEntryPromptAsync(int fieldIndex, string isoCode = "de")
        => FormVoiceCommandFieldInteractionEntryPromptFixture.EnterFieldAndCaptureEntryPromptAsync(
            Contract, fieldIndex, _session, StateTracker, isoCode);
}
