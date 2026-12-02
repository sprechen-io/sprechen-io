namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Rückmeldungen zum Bearbeiten und Vorlesen des Ziffernpuffers.</summary>
public static class FormDigitsEditPrompts
{
    public static string GetDigitsLastDigitRemovedPrompt(FormPromptContext context, string digits)
        => ResolveBufferPrompt(context, digits, FormDialogPromptIds.DigitsLastDigitRemoved);

    public static string GetDigitsLastBlockRemovedPrompt(FormPromptContext context, string digits)
        => ResolveBufferPrompt(context, digits, FormDialogPromptIds.DigitsLastBlockRemoved);

    public static string GetDigitsCurrentReadbackPrompt(FormPromptContext context, string digits)
        => ResolveBufferPrompt(context, digits, FormDialogPromptIds.DigitsCurrentReadback);

    public static string GetDigitsRedictateBlockPrompt(FormPromptContext context)
        => FormPromptResolution.ResolveOptionalContract(context, FormDialogPromptIds.DigitsRedictateBlock);

    private static string ResolveBufferPrompt(FormPromptContext context, string digits, string promptId)
    {
        var contract = context.GetContract();
        ArgumentNullException.ThrowIfNull(digits);

        var normalizedDigits = digits.Trim();
        if (normalizedDigits.Length == 0)
        {
            return FormDigitsWorkflowPrompts.GetDigitsNoValuePrompt(context);
        }

        var parameters = new Dictionary<string, string?>
        {
            [FormPromptTemplateParameterNames.Digits] = normalizedDigits
        };
        var fallback = FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId, parameters);
        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback, parameters);
    }
}
