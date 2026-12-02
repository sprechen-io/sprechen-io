using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormsCatalogLanguageChangeTestTurn
{
    internal const string CaptureFailedTerminalText = "MODELED-CAPTURE-FAILED-TERMINAL";
    internal const string ConfirmationRepeatText = "Bitte sagen Sie ja oder nein.";

    internal static FormsCatalogDialogTurnContext CreateTurnContext(int maxRetries)
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        catalog.SelectionDialog.Prompts =
        [
            new CatalogVoicePrompt
            {
                PromptId = CatalogDialogPromptIds.AppCaptureFailedTerminal,
                Text = new LocalizedText { ["de"] = CaptureFailedTerminalText }
            },
            new CatalogVoicePrompt
            {
                PromptId = CatalogDialogPromptIds.AppConfirmationRepeat,
                Text = new LocalizedText { ["de"] = ConfirmationRepeatText }
            },
            new CatalogVoicePrompt
            {
                PromptId = CatalogDialogPromptIds.AppListIntro,
                Text = new LocalizedText { ["de"] = "Verfügbare Anwendungen: {{count}}." }
            },
            new CatalogVoicePrompt
            {
                PromptId = CatalogDialogPromptIds.AppListItem,
                Text = new LocalizedText { ["de"] = "Nummer {{number}}: {{name}}." }
            },
            new CatalogVoicePrompt
            {
                PromptId = CatalogDialogPromptIds.AppListSelectPrompt,
                Text = new LocalizedText { ["de"] = "Sagen Sie die Nummer oder den Namen." }
            }
        ];

        return CreateTurnContext(catalog, maxRetries, "de", PolitenessLevel.Formal);
    }

    internal static FormsCatalogDialogTurnContext CreateTurnContext(
        FormsCatalog catalog,
        int maxRetries,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var applications = new List<ApplicationInfo>
        {
            new("alpha", "Alpha", "Alpha description", ["target"]),
            new("beta", "Beta", "Beta description", ["other"])
        };
        var matcher = new ApplicationMatcher().CandidateMatcher;
        var candidates = matcher.CreateSnapshot(applications, SelectionRevision.Initial);
        var promptContext = CatalogPromptContext.CreateForCatalog(catalog);

        return new FormsCatalogDialogTurnContext(
            CreateIntentHandler(matcher),
            catalog,
            "language-change-confirmation-test",
            new FormsCatalogDialogTurnSelection(
                new SelectionDialogTurnSnapshot<ApplicationInfo>(
                    candidates,
                    candidates,
                    activeAmbiguity: null,
                    selectedCandidate: null,
                    selectedResolutionKind: null),
                lastPrompt: null),
            new FormsCatalogDialogPromptRuntime(
                promptContext,
                new SelectionDialogInteractionSettings(1.0d, 0, AllowBargeIn: false, 85, 65),
                politenessLevel,
                isoCode,
                noInputTimeoutMs: 500,
                maxRetries));
    }

    private static SelectionDialogCommonIntentHandler<ApplicationInfo> CreateIntentHandler(
        SelectionCandidateMatcher<ApplicationInfo> matcher)
        => new(
            matcher,
            promptIntents: new(
                BuildListPrompt: _ => SelectionDialogPrompt.FromText("list"),
                BuildCancelPrompt: () => SelectionDialogPrompt.FromText("cancel"),
                BuildHelpPrompt: () => SelectionDialogPrompt.FromText("help")),
            resolutionPrompts: new(
                BuildAmbiguityPrompt: _ => SelectionDialogPrompt.FromText("ambiguous"),
                BuildInvalidNumberPrompt: _ => SelectionDialogPrompt.FromText("invalid"),
                BuildNoMatchPrompt: _ => SelectionDialogPrompt.FromText("no match")),
            transitionAfterSelectionAsync: (selected, resolutionKind, _) => Task.FromResult(
                new SelectionDialogIntentStep<ApplicationInfo>(
                    SelectionDialogPhase.Launch,
                    SelectionDialogCandidateTransition<ApplicationInfo>.SelectUnique(selected, resolutionKind),
                    spokenPrompt: null)));
}
