namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Erfasst den Ausgangszustand eines Regelablaufs und stellt ihn bei fehlender Konvergenz wieder her.
/// </summary>
internal interface IFormRuleRollback
{
    FormDialogStateSnapshot TakeSnapshot();

    void RestoreSnapshot(FormDialogStateSnapshot snapshot);
}
