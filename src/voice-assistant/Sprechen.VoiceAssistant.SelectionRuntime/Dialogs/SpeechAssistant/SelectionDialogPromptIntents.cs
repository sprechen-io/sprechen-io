namespace Sprechen.VoiceAssistant.SelectionRuntime.Dialogs.SpeechAssistant;

/// <summary>Stellt die Ansagen für Liste, Abbruch und Hilfe eines Auswahldialogs bereit.</summary>
public readonly record struct SelectionDialogPromptIntents<TSelection>(
    Func<IReadOnlyList<SelectionCandidate<TSelection>>, SelectionDialogPrompt> BuildListPrompt,
    Func<SelectionDialogPrompt> BuildCancelPrompt,
    Func<SelectionDialogPrompt> BuildHelpPrompt)
    where TSelection : class;
