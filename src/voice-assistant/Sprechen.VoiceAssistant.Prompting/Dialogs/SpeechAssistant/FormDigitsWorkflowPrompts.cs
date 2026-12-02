namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Aufforderungen zum Diktieren und Abschließen einer Ziffernfolge.</summary>
public static class FormDigitsWorkflowPrompts
{
    public static string GetDigitsWorkflowPrompt(FormPromptContext context, string digits)
    {
        var contract = context.GetContract();
        ArgumentNullException.ThrowIfNull(digits);

        var normalizedDigits = digits.Trim();
        var promptId = normalizedDigits.Length == 0
            ? FormDialogPromptIds.DigitsWorkflowEmpty
            : FormDialogPromptIds.DigitsWorkflowCaptured;
        var parameters = new Dictionary<string, string?>
        {
            [FormPromptTemplateParameterNames.Digits] = normalizedDigits
        };
        var fallback = normalizedDigits.Length == 0
            ? FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId)
            : FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId, parameters);

        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback, parameters);
    }

    public static string GetDigitsNoValuePrompt(FormPromptContext context)
        => FormPromptResolution.ResolveOptionalContract(context, FormDialogPromptIds.DigitsNoValue);

    public static string GetDigitsContinueOrDonePrompt(FormPromptContext context)
        => FormPromptResolution.ResolveOptionalContract(context, FormDialogPromptIds.DigitsContinueOrDone);
}
