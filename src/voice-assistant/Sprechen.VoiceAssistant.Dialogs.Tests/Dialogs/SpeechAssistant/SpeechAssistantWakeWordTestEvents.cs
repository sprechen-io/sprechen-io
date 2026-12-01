namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantWakeWordTestEvents
{
    internal static SpeechAssistantWakeWordDetectedEvent LexicalWakeWordWithoutCommand(string? correlationId = null) =>
        new("Okay", commandText: null, correlationId: correlationId);

    internal static SpeechAssistantWakeWordMissedEvent MissingLeadingWakeWord(string correlationId) =>
        new(
            status: nameof(WakeWordActivationStatus.MissingLeadingWakeWord),
            confidencePercent: 38,
            correlationId: correlationId);
}
