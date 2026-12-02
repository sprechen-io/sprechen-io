namespace Sprechen.VoiceAssistant.SelectionRuntime.Dialogs.SpeechAssistant;

/// <summary>Liefert Ansagen für Aufnahmefehler und optional für einen nicht verfügbaren Erkenner.</summary>
public readonly record struct SelectionFailurePrompts<TSelection>(
    Func<SelectionDialogTurnSnapshot<TSelection>, CancellationToken, Task<SelectionDialogPrompt>> GetCaptureFailedTerminalPromptAsync,
    Func<SelectionDialogTurnSnapshot<TSelection>, CancellationToken, Task<SelectionDialogPrompt>> GetRecoverableFailurePromptAsync,
    Func<SelectionDialogTurnSnapshot<TSelection>, CancellationToken, Task<SelectionDialogPrompt>>? GetRecognizerUnavailablePromptAsync = null)
    where TSelection : class;
