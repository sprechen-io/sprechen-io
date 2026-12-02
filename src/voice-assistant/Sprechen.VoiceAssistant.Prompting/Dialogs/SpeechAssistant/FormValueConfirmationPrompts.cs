namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Bestätigungsfragen für Werte, Korrekturen und erneute Versuche.</summary>
public static class FormValueConfirmationPrompts
{
    public static string GetReparableConfirmationPrompt(
        FormPromptContext context,
        string fieldLabel,
        string confirmationValue,
        bool includesValue,
        bool offersSpell = true)
        => ResolveReparablePrompt(
            context, fieldLabel, confirmationValue, includesValue,
            offersSpell ? FormDialogPromptIds.ReparableConfirmation : FormDialogPromptIds.ReparableConfirmationNoSpell);

    public static string GetShortReparableConfirmationPrompt(
        FormPromptContext context,
        string fieldLabel,
        string confirmationValue,
        bool includesValue,
        bool offersSpell = true)
        => ResolveReparablePrompt(
            context, fieldLabel, confirmationValue, includesValue,
            offersSpell ? FormDialogPromptIds.ReparableShortConfirmation : FormDialogPromptIds.ReparableShortConfirmationNoSpell);

    public static string GetReparableSpellBackConfirmationPrompt(
        FormPromptContext context,
        string fieldLabel,
        string confirmationValue,
        string phoneticSpellOut,
        string alternativeValue)
    {
        var contract = context.GetContract();
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldLabel);
        ArgumentException.ThrowIfNullOrWhiteSpace(confirmationValue);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneticSpellOut);
        ArgumentException.ThrowIfNullOrWhiteSpace(alternativeValue);

        const string promptId = FormDialogPromptIds.ReparableSpellBackConfirmation;
        var parameters = ConfirmationPromptPrefix.CreateConfirmationPrefixParameters(
            context.IsoCode, fieldLabel, confirmationValue, includesValue: true);
        parameters[FormPromptTemplateParameterNames.PhoneticSpellOut] = phoneticSpellOut.Trim();
        parameters[FormPromptTemplateParameterNames.AlternativeValue] = alternativeValue.Trim();
        var fallback = FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId, parameters);

        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback, parameters);
    }

    public static string GetConfirmationReaskPrompt(FormPromptContext context, ConfirmationUndecidedReason reason)
    {
        var contract = context.GetContract();
        var promptId = reason == ConfirmationUndecidedReason.Silence
            ? FormDialogPromptIds.ConfirmationReaskSilence
            : FormDialogPromptIds.ConfirmationReaskUnrecognized;
        var fallback = FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId);

        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback);
    }

    private static string ResolveReparablePrompt(
        FormPromptContext context,
        string fieldLabel,
        string confirmationValue,
        bool includesValue,
        string promptId)
    {
        var contract = context.GetContract();
        var parameters = ConfirmationPromptPrefix.CreateConfirmationPrefixParameters(
            context.IsoCode, fieldLabel, confirmationValue, includesValue);
        var fallback = FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId, parameters);

        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback, parameters);
    }
}
