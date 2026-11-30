using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionRuntimeOwnerClosureFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormsCatalogIntentRoutingFixture
{
    internal static FormsCatalogDialogTurnContext CreateSearchTurnContext(params CatalogVoicePrompt[] resultPrompts)
        => CreateTurnContext(
            [.. resultPrompts, CreatePrompt(
                CatalogDialogPromptIds.AppNoSearchResults,
                ("de", "Keine Anwendungen fuer '{{query}}' gefunden. Sagen Sie alle Anwendungen."))],
            PolitenessLevel.Formal,
            _ => SelectionDialogPrompt.FromText("help"));

    internal static FormsCatalogDialogTurnContext CreateTurnContext(
        List<CatalogVoicePrompt> prompts,
        PolitenessLevel politenessLevel,
        Func<CatalogPromptContext, SelectionDialogPrompt> buildHelpPrompt)
    {
        var selectionDialog = FormsCatalogIntentTestCatalog.Create().SelectionDialog;
        selectionDialog.Prompts = prompts;
        var catalog = new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            SelectionDialog = selectionDialog
        };
        var promptContext = CatalogPromptContext.CreateForCatalog(catalog);
        var promptRuntime = new FormsCatalogDialogPromptRuntime(
            promptContext,
            new SelectionDialogInteractionSettings(1.0, 0, AllowBargeIn: true, 85, 65),
            politenessLevel,
            "de",
            noInputTimeoutMs: 1000,
            maxRetries: 1);
        var matcher = new ApplicationMatcher().CandidateMatcher;
        var applications = new ApplicationInfo[]
        {
            new("alpha", "Alpha", "Alpha description", ["target"]),
            new("beta", "Beta", "Beta description", ["other"])
        };
        var snapshot = matcher.CreateSnapshot(applications, SelectionRevision.Initial);

        return new FormsCatalogDialogTurnContext(
            CreateLaunchingIntentHandler(matcher, () => buildHelpPrompt(promptContext)),
            catalog,
            "correlation",
            new FormsCatalogDialogTurnSelection(CreateTurnSnapshot(snapshot), lastPrompt: null),
            promptRuntime);
    }
}
