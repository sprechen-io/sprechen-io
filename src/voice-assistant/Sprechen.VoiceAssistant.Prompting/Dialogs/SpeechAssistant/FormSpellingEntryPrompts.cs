using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Einstiegs- und Fortsetzungsfragen beim Buchstabieren.</summary>
public static class FormSpellingEntryPrompts
{
    public static string GetSpellingWorkflowPrompt(FormPromptContext context, string characters)
    {
        var contract = context.GetContract();
        ArgumentNullException.ThrowIfNull(characters);

        var promptId = characters.Trim().Length == 0
            ? FormDialogPromptIds.SpellingWorkflowEmpty
            : FormDialogPromptIds.SpellingWorkflowCaptured;
        var fallback = FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId);
        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback);
    }

    public static string GetSpellingNoValuePrompt(FormPromptContext context)
        => FormPromptResolution.ResolveOptionalContract(context, FormDialogPromptIds.SpellingNoValue);

    public static string GetSpellingContinueOrDonePrompt(FormPromptContext context)
        => FormPromptResolution.ResolveOptionalContract(context, FormDialogPromptIds.SpellingContinueOrDone);

    // Die geschützte Fortsetzung nennt das Abschlusswort ohne Wiederholung der erfassten Zeichen.
    public static string GetSpellingContinueOrDoneProtectedPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormPromptResolution.ResolveOptionalContract(
            new FormPromptContext(contract, isoCode, politenessLevel), FormDialogPromptIds.SpellingContinueOrDoneProtected);
}
