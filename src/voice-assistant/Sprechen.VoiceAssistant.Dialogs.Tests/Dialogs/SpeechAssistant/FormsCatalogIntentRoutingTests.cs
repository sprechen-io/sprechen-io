using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionRuntimeOwnerClosureFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormsCatalogIntentRoutingTests
{
    [Fact]
    public void LanguageIntentClassifier_WhenPrefixContainsTarget_ReturnsLanguageArgument()
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var classifier = new FormsCatalogLanguageIntentClassifier(
            new FormsCatalogPhraseMatcher(),
            new FormsCatalogValueMatcher(),
            CatalogIntentParserFixtures.LanguageTargets,
            CatalogIntentParserFixtures.SupportedIsoCodes);

        var result = classifier.TryClassify(
            catalog,
            "sprache wechseln englisch",
            "de",
            PolitenessLevel.Formal);

        Assert.NotNull(result);
        Assert.Equal(FormsCatalogIntent.ChangeLanguage, result.Intent);
        Assert.Equal("englisch", result.LanguageArgument);
    }

    [Fact]
    public void SearchIntentRoute_WhenNoMatch_PreservesCandidateState()
    {
        var applications = CreateApplications();
        var route = new FormsCatalogSearchIntentRoute(new ApplicationMatcher());
        var context = CreateTurnContext(applications);

        var result = route.Route(
            context,
            new FormsCatalogIntentResult(FormsCatalogIntent.Search, Query: "missing"));

        Assert.Equal(SelectionDialogPhase.Listening, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.Preservation, result.CandidateTransition.Kind);
        Assert.NotNull(result.SpokenPrompt);
    }

    private static FormsCatalogDialogTurnContext CreateTurnContext(List<ApplicationInfo> applications)
    {
        var selectionDialog = FormsCatalogIntentTestCatalog.Create().SelectionDialog;
        selectionDialog.Prompts =
        [
            new CatalogVoicePrompt
            {
                PromptId = CatalogDialogPromptIds.AppNoSearchResults,
                Text = new LocalizedText { ["de"] = "Keine Anwendungen fuer '{{query}}' gefunden. Sagen Sie alle Anwendungen." }
            }
        ];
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
            PolitenessLevel.Formal,
            "de",
            noInputTimeoutMs: 1000,
            maxRetries: 1);

        return new FormsCatalogDialogTurnContext(
            CreateIntentHandler(),
            catalog,
            "correlation",
            new FormsCatalogDialogTurnSelection(
                CreateTurnSnapshot(new ApplicationMatcher().CandidateMatcher.CreateSnapshot(
                    applications,
                    SelectionRevision.Initial)),
                lastPrompt: null),
            promptRuntime);
    }

    private static SelectionDialogCommonIntentHandler<ApplicationInfo> CreateIntentHandler()
    {
        var matcher = new ApplicationMatcher().CandidateMatcher;
        return new(
            matcher,
            buildListPrompt: _ => SelectionDialogPrompt.FromText("list"),
            buildAmbiguityPrompt: _ => SelectionDialogPrompt.FromText("ambiguous"),
            buildCancelPrompt: () => SelectionDialogPrompt.FromText("cancel"),
            buildHelpPrompt: () => SelectionDialogPrompt.FromText("help"),
            buildInvalidNumberPrompt: _ => SelectionDialogPrompt.FromText("invalid"),
            buildNoMatchPrompt: _ => SelectionDialogPrompt.FromText("no match"),
            transitionAfterSelectionAsync: (selected, resolutionKind, _) => Task.FromResult(
                new SelectionDialogIntentStep<ApplicationInfo>(
                    SelectionDialogPhase.Launch,
                    SelectionDialogCandidateTransition<ApplicationInfo>.SelectUnique(selected, resolutionKind),
                    spokenPrompt: null)));
    }

    private static List<ApplicationInfo> CreateApplications()
        =>
        [
            new("alpha", "Alpha", "Alpha description", ["target"]),
            new("beta", "Beta", "Beta description", ["other"])
        ];
}
