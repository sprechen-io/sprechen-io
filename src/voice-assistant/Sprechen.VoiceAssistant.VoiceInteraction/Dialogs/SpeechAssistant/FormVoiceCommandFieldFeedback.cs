namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

internal readonly record struct FormVoiceCommandFieldFeedback(
    FormVoiceCommandAutoHelpTracker AutoHelp,
    FormVoiceCommandUnrecognizedInputEscalationPolicy Escalation);
