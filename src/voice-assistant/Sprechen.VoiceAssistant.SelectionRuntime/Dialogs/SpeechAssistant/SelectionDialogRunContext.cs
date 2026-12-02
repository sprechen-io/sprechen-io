using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.SelectionRuntime.Dialogs.SpeechAssistant;

/// <summary>Trägt das optionale Anfangstranskript sowie Diagnose- und Erkennungskontext eines Auswahllaufs.</summary>
public readonly record struct SelectionDialogRunContext(
    SpeechTranscript? InitialListeningTranscript = null,
    SpeechAssistantTraceContext? Trace = null,
    ISelectionTurnKeyterms? Keyterms = null);
