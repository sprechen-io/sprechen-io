namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionRuntimeOwnerClosureFixture
{
    internal static (
        FormSelectionListeningInputRoute Route,
        FormSelectionDialogSession Session,
        SelectionDialogCommonIntentHandler<FormInfo> IntentHandler,
        SelectionDialogTurnSnapshot<FormInfo> Candidates) CreateFormListeningTurn()
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var session = new FormSelectionDialogSessionFactory(new UserLanguageState())
            .Create(catalog, "sample.catalog", "de", []);
        var route = new FormSelectionListeningInputRoute(
            CatalogIntentParserFixtures.CreateParser());
        var matcher = new FormSelectionMatcher().CandidateMatcher;
        var candidates = CreateTurnSnapshot(
            matcher.CreateSnapshot(session.Forms, SelectionRevision.Initial));
        var intentHandler = new SelectionDialogCommonIntentHandler<FormInfo>(
            matcher,
            buildListPrompt: _ => SelectionDialogPrompt.FromText("list"),
            buildAmbiguityPrompt: _ => SelectionDialogPrompt.FromText("ambiguous"),
            buildCancelPrompt: () => SelectionDialogPrompt.FromText("cancel"),
            buildHelpPrompt: () => SelectionDialogPrompt.FromText("help"),
            buildInvalidNumberPrompt: _ => SelectionDialogPrompt.FromText("invalid"),
            buildNoMatchPrompt: _ => SelectionDialogPrompt.FromText("no match"),
            transitionAfterSelectionAsync: (selected, resolutionKind, _) => Task.FromResult(
                new SelectionDialogIntentStep<FormInfo>(
                    SelectionDialogPhase.Launch,
                    SelectionDialogCandidateTransition<FormInfo>.SelectUnique(selected, resolutionKind),
                    spokenPrompt: null)));

        return (route, session, intentHandler, candidates);
    }

    internal static SelectionCandidateMatcher<string> CreateStringMatcher()
        => new(
            static item => item,
            static item => item,
            static value => value.Trim().ToLowerInvariant().Replace(" ", string.Empty, StringComparison.Ordinal));

    internal static SelectionDialogTurnSnapshot<TSelection> CreateTurnSnapshot<TSelection>(
        SelectionCandidateSnapshot<TSelection> snapshot)
        where TSelection : class
        => new(
            snapshot,
            snapshot,
            activeAmbiguity: null,
            selectedCandidate: null,
            selectedResolutionKind: null);
}
