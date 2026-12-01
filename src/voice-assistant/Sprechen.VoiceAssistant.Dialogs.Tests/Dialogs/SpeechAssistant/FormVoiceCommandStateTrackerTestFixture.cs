using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandStateTrackerTestFixture
{
    internal static FormVoiceCommandStateTracker CreateLooseTracker(string sessionId)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "app/form");
        return new FormVoiceCommandStateTracker(telemetry.Object, session);
    }

    internal static (FormVoiceCommandStateTracker Tracker, Mock<IEvaluationTelemetry> Telemetry) CreateStrictTracker(
        string sessionId,
        params string[] telemetryStates)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "app/form");
        ExpectStateEntries(telemetry, session, telemetryStates);
        return (new FormVoiceCommandStateTracker(telemetry.Object, session), telemetry);
    }

    internal static void ExpectStateEntries(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session,
        params string[] states)
    {
        foreach (var state in states)
        {
            telemetry.Setup(t => t.TrackStateEntry(session, state));
        }
    }

    internal static void AdvanceToListening(FormVoiceCommandStateTracker tracker, string groupId)
    {
        tracker.BeginFieldPrompt(groupId);
        tracker.BeginListening();
    }

    internal static void AdvanceToInterpretation(FormVoiceCommandStateTracker tracker, string groupId)
    {
        AdvanceToListening(tracker, groupId);
        tracker.BeginInterpretation();
    }

    internal static void AdvanceToValidation(FormVoiceCommandStateTracker tracker, string groupId)
    {
        AdvanceToInterpretation(tracker, groupId);
        tracker.BeginValidation();
    }

    internal static void AdvanceToConfirmation(FormVoiceCommandStateTracker tracker, string groupId)
    {
        AdvanceToValidation(tracker, groupId);
        tracker.BeginFieldConfirmation();
    }
}
