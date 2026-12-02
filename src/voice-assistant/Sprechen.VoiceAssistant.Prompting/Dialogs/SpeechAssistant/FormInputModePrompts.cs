using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Hinweise zu Eingabemodi und zur Verfügbarkeit von Befehlen.</summary>
public static class FormInputModePrompts
{
    public static string GetInputModeChangedPrompt(
        FormPromptContext context,
        InputMode inputMode,
        bool teachFullSpellingTail = true)
        => FormInputFeedbackPromptResolver.Default.Resolve(
            context,
            FormInputFeedbackCue.ForInputModeChange(inputMode, teachFullSpellingTail));

    public static string GetLiteralModeCommandBlockedPrompt(FormPromptContext context)
        => FormInputFeedbackPromptResolver.Default.Resolve(context, new(FormDialogPromptIds.LiteralModeCommandBlocked));

    public static string GetVoiceInputForbiddenPrompt(FormPromptContext context, string? silentInputFallback)
        => FormInputFeedbackPromptResolver.Default.Resolve(
            context,
            FormInputFeedbackCue.WithSilentInputAlternative(
                FormDialogPromptIds.VoiceInputForbiddenDefault,
                FormDialogPromptIds.VoiceInputForbiddenWithFallback,
                silentInputFallback));

    public static string GetReadbackOptInPrompt(FormPromptContext context, string fieldLabel)
        => FormInputFeedbackPromptResolver.Default.Resolve(context, FormInputFeedbackCue.ForReadbackOptIn(fieldLabel));

    public static string GetInputModeUnavailablePrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormInputFeedbackPromptResolver.Default.Resolve(new FormPromptContext(contract, isoCode, politenessLevel), new(FormDialogPromptIds.InputModeUnavailable));

    public static string GetCommandParkWaitingPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormInputFeedbackPromptResolver.Default.Resolve(new FormPromptContext(contract, isoCode, politenessLevel), new(FormDialogPromptIds.CommandParkWaiting));
}
