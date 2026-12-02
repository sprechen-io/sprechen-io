namespace Sprechen.VoiceAssistant.SelectionRuntime.Dialogs.SpeechAssistant;

/// <summary>Liefert die Ansagen der regulären Aufnahme- und Ankündigungsphasen.</summary>
public readonly record struct SelectionPhasePrompts<TSelection>(
    Func<SelectionDialogTurnSnapshot<TSelection>, CancellationToken, Task<SelectionDialogPrompt>> GetEmptyItemsPromptAsync,
    Func<SelectionDialogTurnSnapshot<TSelection>, CancellationToken, Task<SelectionDialogPrompt>> GetAnnouncingPromptAsync,
    Func<SelectionDialogTurnSnapshot<TSelection>, CancellationToken, Task<SelectionDialogPrompt>> GetNoInputPromptAsync,
    Func<SelectionDialogTurnSnapshot<TSelection>, CancellationToken, Task<SelectionDialogPrompt>> GetReListenPromptAsync)
    where TSelection : class;
