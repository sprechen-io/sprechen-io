namespace Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

/// <summary>Identifiziert das Zielfeld einer stillen Eingabe.</summary>
/// <param name="LanguageCode">Sprachcode des Dialogs.</param>
/// <param name="ApplicationId">Kennung der Anwendung.</param>
/// <param name="FormId">Kennung des Formulars.</param>
/// <param name="FieldId">Kennung des Feldes.</param>
public readonly record struct FormSilentInputFieldIdentity(
    string LanguageCode,
    string ApplicationId,
    string FormId,
    string FieldId);
