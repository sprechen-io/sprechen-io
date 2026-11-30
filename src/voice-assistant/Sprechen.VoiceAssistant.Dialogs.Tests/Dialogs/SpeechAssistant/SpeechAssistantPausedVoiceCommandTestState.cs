namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantPausedVoiceCommandTestState
{
    internal static SpeechAssistantState CreatePausedVoiceCommandState(SpeechAssistantPauseSnapshot snapshot)
        => SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Paused,
            ActiveDialog = SpeechAssistantDialogKind.VoiceCommand,
            SelectedIsoCode = "de",
            SelectedApplicationId = "app",
            SelectedFormId = "form",
            CorrelationId = "corr",
            PauseSnapshot = snapshot
        };
}
