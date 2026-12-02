namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Bestimmt, welchen Feldkontext und Reparaturhinweis die Ansage verwenden darf.</summary>
/// <param name="FieldLabel">Bezeichnung des betroffenen Felds, sofern bekannt.</param>
/// <param name="UnderstoodValue">Aufbereiteter Wert, sofern vorhanden.</param>
/// <param name="IncludesValue">Gibt an, ob der Wert in die Ansage aufgenommen werden darf.</param>
/// <param name="OffersRepairTurn">Gibt an, ob der nächste Zug einen neuen Wert für dieses Feld entgegennimmt.</param>
public readonly record struct ConstraintViolationRendering(
    string? FieldLabel,
    string? UnderstoodValue,
    bool IncludesValue,
    bool OffersRepairTurn = true);
