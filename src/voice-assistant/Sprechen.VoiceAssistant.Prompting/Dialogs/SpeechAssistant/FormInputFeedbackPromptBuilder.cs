using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>
/// Stellt lokalisierte Rückmeldungen für Formulareingabe und Korrektur bereit.
/// Den Wortlaut bestimmen die zuständigen Resolver aus Vertrags- oder Ersatzvorlagen.
/// </summary>
public static class FormInputFeedbackPromptBuilder
{
    private static readonly FormInputFeedbackFallbackPromptResolver FallbackPromptResolver = new();
    private static readonly FormInputFeedbackContractPromptResolver ContractPromptResolver = new();

    internal static string GetUnrecognizedInputPrompt(string isoCode)
        => FallbackPromptResolver.Resolve(isoCode, new(FormDialogPromptIds.UnrecognizedInput));

    internal static string GetInputModeChangedPrompt(string isoCode, InputMode inputMode)
        => FallbackPromptResolver.Resolve(isoCode, FormInputFeedbackCue.ForInputModeChange(inputMode));

    internal static string GetLiteralModeCommandBlockedPrompt(string isoCode)
        => FallbackPromptResolver.Resolve(isoCode, new(FormDialogPromptIds.LiteralModeCommandBlocked));

    internal static string GetVoiceInputForbiddenPrompt(string isoCode, string? silentInputFallback)
        => FallbackPromptResolver.Resolve(
            isoCode,
            FormInputFeedbackCue.WithSilentInputAlternative(
                FormDialogPromptIds.VoiceInputForbiddenDefault,
                FormDialogPromptIds.VoiceInputForbiddenWithFallback,
                silentInputFallback));

    internal static string GetReadbackOptInPrompt(string isoCode, string fieldLabel, PolitenessLevel politenessLevel)
        => FallbackPromptResolver.Resolve(isoCode, FormInputFeedbackCue.ForReadbackOptIn(fieldLabel), politenessLevel);

    internal static string GetCorrectionRequestedPrompt(string isoCode)
        => FallbackPromptResolver.Resolve(isoCode, new(FormDialogPromptIds.CorrectionRequested));

    internal static string GetSilentInputOfferPrompt(string isoCode, string? silentInputFallback)
        => FallbackPromptResolver.Resolve(
            isoCode,
            FormInputFeedbackCue.WithSilentInputAlternative(
                FormDialogPromptIds.SilentInputOfferDefault,
                FormDialogPromptIds.SilentInputOfferWithFallback,
                silentInputFallback));

    internal static string GetAmbiguousInputVsCommandPrompt(string isoCode, string transcript, string? commandLabel)
        => FallbackPromptResolver.ResolveAmbiguousInput(isoCode, transcript, commandLabel);

    internal static string? GetSilentInputFallbackLabel(string isoCode, string silentInputFallback)
        => FallbackPromptResolver.ResolveSilentInputFallbackLabel(isoCode, silentInputFallback);

    public static string GetUnrecognizedInputPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(contract, isoCode, politenessLevel, new(FormDialogPromptIds.UnrecognizedInput));

    public static string GetUnrecognizedInputWithTranscriptPrompt(
        FormContract contract,
        string isoCode,
        string transcript,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(
            contract, isoCode, politenessLevel,
            FormInputFeedbackCue.WithTranscript(FormDialogPromptIds.UnrecognizedInputWithTranscript, transcript));

    public static string GetUnrecognizedInputSecondPrompt(
        FormContract contract,
        string isoCode,
        string transcript,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(
            contract, isoCode, politenessLevel,
            FormInputFeedbackCue.WithTranscript(FormDialogPromptIds.UnrecognizedInputSecond, transcript));

    public static string GetUnrecognizedInputThirdPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(contract, isoCode, politenessLevel, new(FormDialogPromptIds.UnrecognizedInputThird));

    public static string GetUnrecognizedInputThirdBeforeHelpPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(contract, isoCode, politenessLevel, new(FormDialogPromptIds.UnrecognizedInputThirdBeforeHelp));

    public static string GetInputModeChangedPrompt(
        FormContract contract,
        string isoCode,
        InputMode inputMode,
        PolitenessLevel politenessLevel,
        bool teachFullSpellingTail = true)
        => ContractPromptResolver.Resolve(
            contract, isoCode, politenessLevel,
            FormInputFeedbackCue.ForInputModeChange(inputMode, teachFullSpellingTail));

    public static string GetLiteralModeCommandBlockedPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(contract, isoCode, politenessLevel, new(FormDialogPromptIds.LiteralModeCommandBlocked));

    public static string GetVoiceInputForbiddenPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel,
        string? silentInputFallback)
        => ContractPromptResolver.Resolve(
            contract, isoCode, politenessLevel,
            FormInputFeedbackCue.WithSilentInputAlternative(
                FormDialogPromptIds.VoiceInputForbiddenDefault,
                FormDialogPromptIds.VoiceInputForbiddenWithFallback,
                silentInputFallback));

    public static string GetReadbackOptInPrompt(
        FormContract contract,
        string isoCode,
        string fieldLabel,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(contract, isoCode, politenessLevel, FormInputFeedbackCue.ForReadbackOptIn(fieldLabel));

    public static string GetInputModeUnavailablePrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(contract, isoCode, politenessLevel, new(FormDialogPromptIds.InputModeUnavailable));

    public static string GetSilentInputUnavailablePrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(contract, isoCode, politenessLevel, new(FormDialogPromptIds.SilentInputUnavailable));

    public static string GetCommandParkWaitingPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(contract, isoCode, politenessLevel, new(FormDialogPromptIds.CommandParkWaiting));

    public static string GetCorrectionRequestedPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.Resolve(contract, isoCode, politenessLevel, new(FormDialogPromptIds.CorrectionRequested));

    public static string GetSilentInputOfferPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel,
        string? silentInputFallback)
        => ContractPromptResolver.Resolve(
            contract, isoCode, politenessLevel,
            FormInputFeedbackCue.WithSilentInputAlternative(
                FormDialogPromptIds.SilentInputOfferDefault,
                FormDialogPromptIds.SilentInputOfferWithFallback,
                silentInputFallback));

    public static string GetAmbiguousInputVsCommandPrompt(
        FormContract contract,
        string isoCode,
        string transcript,
        string? commandLabel,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.ResolveAmbiguousInput(contract, isoCode, transcript, commandLabel, politenessLevel);

    public static string? GetSilentInputFallbackLabel(
        FormContract contract,
        string isoCode,
        string silentInputFallback,
        PolitenessLevel politenessLevel)
        => ContractPromptResolver.ResolveSilentInputFallbackLabel(contract, isoCode, silentInputFallback, politenessLevel);
}
