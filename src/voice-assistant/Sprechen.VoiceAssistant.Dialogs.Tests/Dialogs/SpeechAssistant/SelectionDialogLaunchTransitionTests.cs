using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionDialogTransitionTestInputs;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogLaunchTransitionTests))]
public sealed class SelectionDialogLaunchTransitionTests
{
    [Theory]
    [InlineData(ConfirmationPolicy.Never)]
    [InlineData(ConfirmationPolicy.Ambiguous)]
    public async Task FormsCatalogPolicy_WhenStableNumberIsDeterministic_LaunchesWithoutConfirmation(
        ConfirmationPolicy confirmationPolicy)
    {
        var selected = CreateApplicationCandidate();

        var result = await new FormsCatalogSelectionTransitionPolicy(new SelectionConfirmationPolicyEvaluator())
            .EvaluateAsync(
                selected,
                SelectionCandidateResolutionKind.StableNumber,
                confirmationPolicy,
                CreatePromptContext(),
                PolitenessLevel.Formal,
                "en",
                CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Launch, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.UniqueSelection, result.CandidateTransition.Kind);
        Assert.Same(selected, result.CandidateTransition.Candidate);
        Assert.Equal(SelectionCandidateResolutionKind.StableNumber, result.CandidateTransition.ResolutionKind);
        Assert.Null(result.SpokenPrompt);
    }

    [Theory]
    [InlineData(ConfirmationPolicy.Never)]
    [InlineData(ConfirmationPolicy.Ambiguous)]
    public async Task FormSelectionPolicy_WhenStableNumberIsDeterministic_LaunchesWithoutConfirmation(
        ConfirmationPolicy confirmationPolicy)
    {
        var selected = CreateFormCandidate();
        var context = CreateFormTransitionContext(confirmationPolicy);

        var result = await new FormSelectionTransitionPolicy(new SelectionConfirmationPolicyEvaluator())
            .EvaluateAsync(
                selected,
                SelectionCandidateResolutionKind.StableNumber,
                context,
                CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Launch, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.UniqueSelection, result.CandidateTransition.Kind);
        Assert.Same(selected, result.CandidateTransition.Candidate);
        Assert.Equal(SelectionCandidateResolutionKind.StableNumber, result.CandidateTransition.ResolutionKind);
        Assert.Null(result.SpokenPrompt);
    }

    [Fact]
    public async Task FormSelectionListeningInputRoute_WhenDomainTransitionLaunches_PreservesDecision()
    {
        // Die allgemeine Auswahlregel bewertet die Konfidenz. Diese Route wertet
        // die Eingabe aus und übernimmt den vom Absichtshandler gelieferten Übergang.
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var session = new FormSelectionDialogSessionFactory(new UserLanguageState())
            .Create(catalog, "sample.catalog", "de", []);
        var route = new FormSelectionListeningInputRoute(
            new FormsCatalogIntentParser(new FormsCatalogIntentMatcher(), CatalogIntentParserFixtures.LanguageTargets, CatalogIntentParserFixtures.LanguageCatalog));
        var matcher = new FormSelectionMatcher().CandidateMatcher;
        var snapshot = matcher.CreateSnapshot(session.Forms, SelectionRevision.Initial);
        var candidates = SelectionRuntimeOwnerClosureFixture.CreateTurnSnapshot(snapshot);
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

        var result = await route.ProcessAsync(
            session,
            intentHandler,
            "Formular",
            candidates,
            lastPrompt: null,
            CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Launch, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.UniqueSelection, result.CandidateTransition.Kind);
        Assert.NotNull(result.CandidateTransition.Candidate);
        Assert.Null(result.SpokenPrompt);
    }
}
