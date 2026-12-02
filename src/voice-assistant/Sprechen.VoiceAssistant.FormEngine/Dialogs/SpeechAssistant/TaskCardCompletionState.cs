namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>Erfasst den Abschlusszustand für den Abgleich einer Aufgabenkarte.</summary>
/// <param name="ProcessSubmitted">Gibt an, ob das Formular abgeschickt wurde.</param>
/// <param name="RequiredFieldsTotal">Anzahl der Pflichtfelder.</param>
/// <param name="RequiredFieldsCompleted">Anzahl der ausgefüllten Pflichtfelder.</param>
/// <param name="OpenBlockingValidationCount">Anzahl der offenen blockierenden Validierungsfehler.</param>
/// <param name="TerminationClassification">Modellierter Grund für das Beenden der Aufgabe.</param>
public readonly record struct TaskCardCompletionState(
    bool ProcessSubmitted,
    int RequiredFieldsTotal,
    int RequiredFieldsCompleted,
    int OpenBlockingValidationCount,
    string TerminationClassification);
