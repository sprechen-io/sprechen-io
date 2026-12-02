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
        var intentHandler = CreateLaunchingIntentHandler(matcher, () => SelectionDialogPrompt.FromText("help"));

        return (route, session, intentHandler, candidates);
    }

    internal static SelectionDialogCommonIntentHandler<TSelection> CreateLaunchingIntentHandler<TSelection>(
        SelectionCandidateMatcher<TSelection> matcher,
        Func<SelectionDialogPrompt> buildHelpPrompt)
        where TSelection : class
        => new(
            matcher,
            promptIntents: new(
                BuildListPrompt: _ => SelectionDialogPrompt.FromText("list"),
                BuildCancelPrompt: () => SelectionDialogPrompt.FromText("cancel"),
                BuildHelpPrompt: buildHelpPrompt),
            resolutionPrompts: new(
                BuildAmbiguityPrompt: _ => SelectionDialogPrompt.FromText("ambiguous"),
                BuildInvalidNumberPrompt: _ => SelectionDialogPrompt.FromText("invalid"),
                BuildNoMatchPrompt: _ => SelectionDialogPrompt.FromText("no match")),
            transitionAfterSelectionAsync: (selected, resolutionKind, _) => Task.FromResult(
                new SelectionDialogIntentStep<TSelection>(
                    SelectionDialogPhase.Launch,
                    SelectionDialogCandidateTransition<TSelection>.SelectUnique(selected, resolutionKind),
                    spokenPrompt: null)));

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
