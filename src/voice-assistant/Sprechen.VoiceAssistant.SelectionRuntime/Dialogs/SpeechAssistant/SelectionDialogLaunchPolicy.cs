namespace Sprechen.VoiceAssistant.SelectionRuntime.Dialogs.SpeechAssistant;

/// <summary>Legt Interaktion, Wiederholungen und Aufnahmezeit für einen Auswahllauf fest.</summary>
public readonly record struct SelectionDialogLaunchPolicy(
    SelectionDialogInteractionSettings InteractionSettings,
    int MaxRetries,
    int NoInputTimeoutMs);
