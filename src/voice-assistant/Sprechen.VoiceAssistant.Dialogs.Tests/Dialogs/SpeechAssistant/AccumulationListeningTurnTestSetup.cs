using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class AccumulationListeningTurnTestSetup
{
    internal static EvaluationSession CreateSession()
        => new("test-session", EvaluationChannel.Voice, "test-app", "form-1");

    internal static FormVoiceCommandStateTracker CreateListeningStateTracker(
        IEvaluationTelemetry telemetry,
        EvaluationSession session)
    {
        var tracker = new FormVoiceCommandStateTracker(telemetry, session);
        tracker.BeginFieldPrompt("main");
        tracker.BeginListening();
        return tracker;
    }

    internal static FormVoiceCommandAutoHelpTracker CreateAutoHelpTracker(
        string isoCode = "de",
        IFormVoiceCommandPromptService? promptService = null)
        => new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings(),
            promptService ?? new Mock<IFormVoiceCommandPromptService>(MockBehavior.Loose).Object,
            new Mock<IFormVoiceCommandDialogStateTracker>(MockBehavior.Loose).Object,
            new Mock<IFormDialogRuntime>(MockBehavior.Loose).Object,
            isoCode);
}
