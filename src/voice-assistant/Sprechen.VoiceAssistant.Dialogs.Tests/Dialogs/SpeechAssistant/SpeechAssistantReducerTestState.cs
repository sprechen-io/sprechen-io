namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantReducerTestState
{
    internal static SpeechAssistantState InPhase(SpeechAssistantPhase phase, string selectedIsoCode) =>
        SpeechAssistantState.Initial with { Phase = phase, SelectedIsoCode = selectedIsoCode };

    internal static SpeechAssistantState Armed(string selectedIsoCode) =>
        InPhase(SpeechAssistantPhase.Armed, selectedIsoCode);

    internal static SpeechAssistantState EngagedWithSelectedForm(SpeechAssistantDialogKind dialog) =>
        SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Engaged,
            ActiveDialog = dialog,
            SelectedApplicationId = "app",
            SelectedFormId = "form"
        };

    internal static SpeechAssistantState VoiceCommandWithSelectedForm()
        => EngagedWithSelectedForm(SpeechAssistantDialogKind.VoiceCommand) with
        {
            SelectedIsoCode = "de",
            CorrelationId = "corr"
        };

    internal static SpeechAssistantState PausedVoiceCommand(SpeechAssistantPauseSnapshot snapshot)
        => VoiceCommandWithSelectedForm() with
        {
            Phase = SpeechAssistantPhase.Paused,
            PauseSnapshot = snapshot
        };
}
