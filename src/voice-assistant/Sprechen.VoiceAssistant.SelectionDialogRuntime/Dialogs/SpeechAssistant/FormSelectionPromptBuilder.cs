using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Stellt Ansagen für die Formularauswahl und deren eigene Modellschlüssel bereit.
/// </summary>
internal static class FormSelectionPromptBuilder
{
    private static readonly FormSelectionInventoryPromptBuilder InventoryPrompts = new();
    internal static readonly SelectionCommonIntentPromptIds CommonIntentPromptIds = new()
    {
        Confirmation = CatalogDialogPromptIds.FormConfirmation,
        LowConfidenceConfirm = CatalogDialogPromptIds.FormLowConfidenceConfirm,
        ExplicitAuthorization = CatalogDialogPromptIds.FormExplicitAuthorization,
        VerificationUnavailable = CatalogDialogPromptIds.FormVerificationUnavailable,
        InitialConfirmationHelp = CatalogDialogPromptIds.FormInitialConfirmationHelp,
        ExplicitAuthorizationHelp = CatalogDialogPromptIds.FormExplicitAuthorizationHelp,
        ConfidenceFaultRetryHelp = CatalogDialogPromptIds.FormConfidenceFaultRetryHelp,
        NotOpenedReselect = CatalogDialogPromptIds.FormNotOpenedReselect,
        VerificationFailedTerminal = CatalogDialogPromptIds.FormVerificationFailedTerminal,
        RepairExhaustedTerminal = CatalogDialogPromptIds.FormRepairExhaustedTerminal,
        CaptureFailedTerminal = CatalogDialogPromptIds.FormCaptureFailedTerminal,
        ConfirmationRepeat = CatalogDialogPromptIds.FormConfirmationRepeat,
        ListIntro = CatalogDialogPromptIds.FormListIntro,
        ListItem = CatalogDialogPromptIds.FormListItem,
        Launch = CatalogDialogPromptIds.FormLaunch,
        Help = CatalogDialogPromptIds.FormHelp,
        Cancelled = CatalogDialogPromptIds.FormCancelled,
        Unrecognized = CatalogDialogPromptIds.FormUnrecognized,
        NoInput = CatalogDialogPromptIds.FormNoInput,
        NoItems = CatalogDialogPromptIds.FormNoForms,
        NoMatch = CatalogDialogPromptIds.FormNoMatch,
        InvalidNumber = CatalogDialogPromptIds.FormInvalidNumber
    };

    internal static readonly SelectionCommonIntentPromptBuilder<FormInfo> CommonIntentPrompts =
        new(CommonIntentPromptIds, form => form.DisplayName);

    internal static SelectionDialogPrompt GetAnnouncingPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<FormInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        => InventoryPrompts.GetAnnouncingPrompt(promptContext, candidates, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetSingleFormPrompt(
        CatalogPromptContext promptContext,
        FormInfo form,
        string isoCode,
        PolitenessLevel politenessLevel)
        => InventoryPrompts.GetSingleFormPrompt(promptContext, form, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetListPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<FormInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        => InventoryPrompts.GetListPrompt(promptContext, candidates, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetAmbiguityPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<FormInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        => InventoryPrompts.GetAmbiguityPrompt(promptContext, candidates, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetPrerequisitesNotMetPrompt(
        CatalogPromptContext promptContext,
        FormInfo form,
        IReadOnlyList<string> missingPrerequisites,
        string isoCode,
        PolitenessLevel politenessLevel)
        => InventoryPrompts.GetPrerequisitesNotMetPrompt(promptContext, form, missingPrerequisites, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetReListenPrompt(
        CatalogPromptContext promptContext,
        string isoCode,
        PolitenessLevel politenessLevel)
        => CatalogPromptComposer.BuildTextSelectionPrompt(
            promptContext,
            CatalogDialogPromptIds.FormReListen,
            isoCode,
            politenessLevel);
}
