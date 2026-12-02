namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Ansagen für freigegebene und nicht verfügbare Buchstabierwerte.</summary>
public static class FormSpellingReadbackPrompts
{
    public static string GetSpellingCurrentReadbackPrompt(FormPromptContext context, string characters)
    {
        var contract = context.GetContract();
        ArgumentNullException.ThrowIfNull(characters);

        var normalized = characters.Trim();
        if (normalized.Length == 0)
        {
            return FormSpellingEntryPrompts.GetSpellingNoValuePrompt(context);
        }

        const string promptId = FormDialogPromptIds.SpellingCurrentReadback;
        var parameters = new Dictionary<string, string?>
        {
            [FormPromptTemplateParameterNames.Characters] = normalized
        };
        var fallback = FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId, parameters);
        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback, parameters);
    }

    public static string GetSpellingReadbackUnavailablePrompt(FormPromptContext context)
        => FormPromptResolution.ResolveOptionalContract(context, FormDialogPromptIds.SpellingReadbackUnavailable);
}
