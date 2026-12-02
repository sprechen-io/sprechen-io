namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Setzt Feld und gegebenenfalls Wert in das gemeinsame Bestätigungspräfix ein.</summary>
internal static class ConfirmationPromptPrefix
{
    internal static Dictionary<string, string?> CreateConfirmationPrefixParameters(
        string isoCode,
        string fieldLabel,
        string confirmationValue,
        bool includesValue)
        => new()
        {
            [FormPromptTemplateParameterNames.ConfirmationPrefix] =
                ResolveConfirmationPrefix(isoCode, fieldLabel, confirmationValue, includesValue)
        };

    // Der Wortlaut des gesprochenen Bestätigungspräfixes stammt für jede Sprache aus dem
    // Katalog. Feldbezeichnung und gegebenenfalls Wert werden in die passende Vorlage eingesetzt.
    // Die deutsche Vorlage bindet die Feldbezeichnung in eine Wortgruppe ein, um isolierte Einwortsegmente zu vermeiden.
    private static string ResolveConfirmationPrefix(
        string isoCode,
        string fieldLabel,
        string confirmationValue,
        bool includesValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldLabel);
        ArgumentNullException.ThrowIfNull(confirmationValue);

        var label = fieldLabel.Trim();
        var value = confirmationValue.Trim();

        return includesValue
            ? FormPromptResolution.ResolveFallbackPrompt(
                isoCode,
                FormDialogPromptIds.ConfirmationPrefixWithValue,
                new Dictionary<string, string?>
                {
                    [FormPromptTemplateParameterNames.FieldLabel] = label,
                    [FormPromptTemplateParameterNames.FieldValue] = value
                })
            : FormPromptResolution.ResolveFallbackPrompt(
                isoCode,
                FormDialogPromptIds.ConfirmationPrefixLabelOnly,
                new Dictionary<string, string?>
                {
                    [FormPromptTemplateParameterNames.FieldLabel] = label
                });
    }
}
