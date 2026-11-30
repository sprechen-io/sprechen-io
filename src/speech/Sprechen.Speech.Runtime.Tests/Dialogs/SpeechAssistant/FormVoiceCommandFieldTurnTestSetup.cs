namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldTurnTestSetup
{
    internal static FormVoiceCommandFieldFeedback CreateDefaultFeedback(FormVoiceCommandAutoHelpTracker autoHelp)
        => new FormVoiceCommandFieldFeedback(autoHelp, new FormVoiceCommandUnrecognizedInputEscalationPolicy());
}
