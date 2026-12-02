namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Rückfragen zum Abbruch und Hinweise zur Sperrzeit.</summary>
public static class FormCancellationPrompts
{
    public static string GetCancelConfirmationPrompt(FormPromptContext context)
    {
        var contract = context.GetContract();
        const string promptId = FormDialogPromptIds.CancelConfirmation;
        var fallback = FormPromptResolution.ResolveFallbackPrompt(
            context.IsoCode,
            FormDialogPromptIdVariantResolver.ResolvePolitenessVariantPromptId(promptId, context.PolitenessLevel));

        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback);
    }

    public static string GetCancelRefractoryPrompt(FormPromptContext context)
    {
        var contract = context.GetContract();
        const string promptId = FormDialogPromptIds.CancelRefractory;
        var fallback = FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId);

        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback);
    }
}
