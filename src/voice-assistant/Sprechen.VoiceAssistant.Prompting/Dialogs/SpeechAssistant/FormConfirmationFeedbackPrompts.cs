namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Rückmeldungen zu übernommenen und nicht sprechbaren Werten.</summary>
public static class FormConfirmationFeedbackPrompts
{
    public static string GetSpokenValueUnavailablePrompt(FormPromptContext context)
    {
        var contract = context.GetContract();
        const string promptId = FormDialogPromptIds.SpokenValueUnavailable;
        var fallback = FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, promptId);

        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback);
    }

    /// <summary>
    /// Nennt Feld und übernommenen Wert, etwa nach Abschluss einer Mehrfachauswahl.
    /// </summary>
    public static string GetCommitAcceptedNamingValuePrompt(
        string isoCode,
        string fieldLabel,
        string confirmationValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldLabel);
        ArgumentException.ThrowIfNullOrWhiteSpace(confirmationValue);

        return FormPromptResolution.ResolveFallbackPrompt(
            isoCode,
            FormDialogPromptIds.CommitAcceptedNamingValue,
            ConfirmationPromptPrefix.CreateConfirmationPrefixParameters(isoCode, fieldLabel, confirmationValue, includesValue: true));
    }
}
