using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Angebote, Alternativen und Rückmeldungen zur stillen Eingabe.</summary>
public static class FormSilentInputFeedbackPrompts
{
    public static string GetSilentInputUnavailablePrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormInputFeedbackPromptResolver.Default.Resolve(new FormPromptContext(contract, isoCode, politenessLevel), new(FormDialogPromptIds.SilentInputUnavailable));

    public static string GetCorrectionRequestedPrompt(FormPromptContext context)
        => FormInputFeedbackPromptResolver.Default.Resolve(context, new(FormDialogPromptIds.CorrectionRequested));

    public static string GetSilentInputOfferPrompt(FormPromptContext context, string? silentInputFallback)
        => FormInputFeedbackPromptResolver.Default.Resolve(
            context,
            FormInputFeedbackCue.WithSilentInputAlternative(
                FormDialogPromptIds.SilentInputOfferDefault,
                FormDialogPromptIds.SilentInputOfferWithFallback,
                silentInputFallback));

    public static string? GetSilentInputFallbackLabel(FormPromptContext context, string silentInputFallback)
        => FormInputFeedbackPromptResolver.Default.ResolveSilentInputFallbackLabel(context, silentInputFallback);
}
