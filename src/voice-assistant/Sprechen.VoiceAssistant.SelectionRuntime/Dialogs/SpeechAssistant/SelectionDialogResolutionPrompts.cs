namespace Sprechen.VoiceAssistant.SelectionRuntime.Dialogs.SpeechAssistant;

/// <summary>Stellt die Ansagen für mehrdeutige, ungültige oder erfolglose Auswahlen bereit.</summary>
public readonly record struct SelectionDialogResolutionPrompts<TSelection>(
    Func<IReadOnlyList<SelectionCandidate<TSelection>>, SelectionDialogPrompt> BuildAmbiguityPrompt,
    Func<int, SelectionDialogPrompt> BuildInvalidNumberPrompt,
    Func<string?, SelectionDialogPrompt> BuildNoMatchPrompt)
    where TSelection : class;
