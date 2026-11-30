using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Stellt Ansagen für die Anwendungsauswahl und deren eigene Modellschlüssel bereit.
/// </summary>
internal static class FormsCatalogPromptBuilder
{
    private static readonly FormsCatalogInventoryPromptBuilder InventoryPrompts = new();
    private static readonly FormsCatalogSearchPromptBuilder SearchPrompts = new();
    internal static readonly SelectionCommonIntentPromptIds CommonIntentPromptIds = new()
    {
        Confirmation = CatalogDialogPromptIds.AppConfirmation,
        LowConfidenceConfirm = CatalogDialogPromptIds.AppLowConfidenceConfirm,
        ExplicitAuthorization = CatalogDialogPromptIds.AppExplicitAuthorization,
        VerificationUnavailable = CatalogDialogPromptIds.AppVerificationUnavailable,
        InitialConfirmationHelp = CatalogDialogPromptIds.AppInitialConfirmationHelp,
        ExplicitAuthorizationHelp = CatalogDialogPromptIds.AppExplicitAuthorizationHelp,
        ConfidenceFaultRetryHelp = CatalogDialogPromptIds.AppConfidenceFaultRetryHelp,
        NotOpenedReselect = CatalogDialogPromptIds.AppNotOpenedReselect,
        VerificationFailedTerminal = CatalogDialogPromptIds.AppVerificationFailedTerminal,
        RepairExhaustedTerminal = CatalogDialogPromptIds.AppRepairExhaustedTerminal,
        CaptureFailedTerminal = CatalogDialogPromptIds.AppCaptureFailedTerminal,
        ConfirmationRepeat = CatalogDialogPromptIds.AppConfirmationRepeat,
        ListIntro = CatalogDialogPromptIds.AppListIntro,
        ListItem = CatalogDialogPromptIds.AppListItem,
        Launch = CatalogDialogPromptIds.AppLaunch,
        Help = CatalogDialogPromptIds.AppHelp,
        Cancelled = CatalogDialogPromptIds.AppCancelled,
        Unrecognized = CatalogDialogPromptIds.AppUnrecognized,
        NoInput = CatalogDialogPromptIds.AppNoInput,
        NoItems = CatalogDialogPromptIds.AppNoApplications,
        NoMatch = CatalogDialogPromptIds.AppNoMatch,
        InvalidNumber = CatalogDialogPromptIds.AppInvalidNumber
    };

    internal static readonly SelectionCommonIntentPromptBuilder<ApplicationInfo> CommonIntentPrompts =
        new(CommonIntentPromptIds, app => app.DisplayName);

    internal static SelectionDialogPrompt GetAnnouncingPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<ApplicationInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        => InventoryPrompts.GetAnnouncingPrompt(promptContext, candidates, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetListPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<ApplicationInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        => InventoryPrompts.GetListPrompt(promptContext, candidates, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetAmbiguityPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<ApplicationInfo>> candidates,
        string isoCode,
        PolitenessLevel politenessLevel)
        => InventoryPrompts.GetAmbiguityPrompt(promptContext, candidates, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetSearchResultsPrompt(
        CatalogPromptContext promptContext,
        IReadOnlyList<SelectionCandidate<ApplicationInfo>> candidates,
        string? query,
        string isoCode,
        PolitenessLevel politenessLevel)
        => SearchPrompts.GetSearchResultsPrompt(promptContext, candidates, query, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetReListenPrompt(
        CatalogPromptContext promptContext,
        string isoCode,
        PolitenessLevel politenessLevel)
        => CatalogPromptComposer.BuildTextSelectionPrompt(
            promptContext,
            CatalogDialogPromptIds.AppReListen,
            isoCode,
            politenessLevel);

    internal static SelectionDialogPrompt GetNoSearchResultsPrompt(
        CatalogPromptContext promptContext,
        string? query,
        string isoCode,
        PolitenessLevel politenessLevel)
        => SearchPrompts.GetNoSearchResultsPrompt(promptContext, query, isoCode, politenessLevel);

    internal static SelectionDialogPrompt GetNoDescriptionPrompt(
        CatalogPromptContext promptContext,
        string isoCode,
        PolitenessLevel politenessLevel)
        => SearchPrompts.GetNoDescriptionPrompt(promptContext, isoCode, politenessLevel);
}
