using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.PromptTemplates;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogIntentRoutingFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormsCatalogDialogIntentRouterTests
{
    [Theory]
    [InlineData(PolitenessLevel.Formal, "Sagen Sie")]
    [InlineData(PolitenessLevel.Informal, "Sag")]
    public async Task ProcessIntentAsync_WithGermanHelpUtterance_SpeaksGermanCommandList(
        PolitenessLevel politenessLevel,
        string expectedOpening)
    {
        var router = CreateRouter();
        var context = CreateTurnContextWithModeledHelpPrompt(politenessLevel);
        var intentParser = CatalogIntentParserFixtures.CreateParser();

        var helpIntent = intentParser.Parse(
            context.Catalog,
            "hilfe",
            "de",
            PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Help, helpIntent.Intent);

        var result = await router.ProcessIntentAsync(context, helpIntent, CancellationToken.None);

        Assert.NotNull(result.SpokenPrompt);
        var spoken = result.SpokenPrompt!.Text;
        Assert.StartsWith(expectedOpening, spoken, StringComparison.Ordinal);
        Assert.Contains("alle Anwendungen", spoken, StringComparison.Ordinal);
        Assert.Contains("Suche nach", spoken, StringComparison.Ordinal);
        Assert.Contains("Nummer", spoken, StringComparison.Ordinal);
        Assert.Contains("wiederholen", spoken, StringComparison.Ordinal);
        Assert.Contains("abbrechen", spoken, StringComparison.Ordinal);
        Assert.DoesNotContain("You can say", spoken, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProcessIntentAsync_WithSearchResults_ReplacesVisibleCandidateSnapshot()
    {
        var router = CreateRouter();
        var context = CreateTurnContext();

        var result = await router.ProcessIntentAsync(
            context,
            new FormsCatalogIntentResult(FormsCatalogIntent.Search, Query: "target"),
            CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Listening, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.VisibleReplacement, result.CandidateTransition.Kind);
        var replacement = Assert.IsType<SelectionCandidateSnapshot<ApplicationInfo>>(
            result.CandidateTransition.Snapshot);
        var candidate = Assert.Single(replacement.Candidates);
        Assert.Equal("alpha", candidate.Identifier);
        Assert.Equal(1, candidate.StableNumber);
        Assert.Equal(context.Candidates.Revision.Next(), replacement.Revision);
        Assert.NotNull(result.SpokenPrompt);
    }

    [Fact]
    public async Task ProcessIntentAsync_WithSearchWithoutResults_PreservesCandidateState()
    {
        var router = CreateRouter();
        var context = CreateTurnContext();

        var result = await router.ProcessIntentAsync(
            context,
            new FormsCatalogIntentResult(FormsCatalogIntent.Search, Query: "missing"),
            CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Listening, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.Preservation, result.CandidateTransition.Kind);
        Assert.Null(result.CandidateTransition.Snapshot);
        Assert.NotNull(result.SpokenPrompt);
    }

    [Fact]
    public async Task ProcessIntentAsync_WithChangeLanguage_DelegatesToLanguageChangeRoute()
    {
        string? observedLanguageTarget = null;
        var router = CreateRouter(
            (context, rawLanguageTarget, _) =>
            {
                observedLanguageTarget = rawLanguageTarget;
                return Task.FromResult(FormsCatalogIntentHandlingResult.SilentRestartTerminal("en"));
            });
        var context = CreateTurnContext();

        var result = await router.ProcessIntentAsync(
            context,
            new FormsCatalogIntentResult(FormsCatalogIntent.ChangeLanguage, LanguageArgument: "englisch"),
            CancellationToken.None);

        Assert.Equal("englisch", observedLanguageTarget);
        Assert.Equal(SelectionDialogCompletionReason.RestartRequested, result.CompletionReason);
        Assert.Equal("en", result.RestartIsoCode);
    }

    [Theory]
    [InlineData("hilfe")]
    [InlineData("wiederholen")]
    [InlineData("alle anwendungen")]
    public async Task ProcessPendingLanguageTargetAsync_WithPromptControl_ReissuesLanguageTargetPrompt(
        string transcript)
    {
        const string languageTargetPrompt = "Bitte nennen Sie eine unterstuetzte Sprache.";
        var languageChangeCallCount = 0;
        string? observedLanguageTarget = "not-called";
        var router = CreateRouter(
            (context, rawLanguageTarget, _) =>
            {
                languageChangeCallCount++;
                observedLanguageTarget = rawLanguageTarget;
                return Task.FromResult(new FormsCatalogIntentHandlingResult(
                    SelectionDialogPhase.Listening,
                    SelectionDialogCandidateTransition<ApplicationInfo>.Preserve(),
                    SelectionDialogPrompt.FromText(languageTargetPrompt),
                    ExpectsLanguageTarget: true));
            });
        var context = CreateTurnContext();

        var result = await router.ProcessPendingLanguageTargetAsync(
            context,
            transcript,
            CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Listening, result.NextPhase);
        Assert.True(result.ExpectsLanguageTarget);
        Assert.Null(result.CompletionReason);
        Assert.Equal(languageTargetPrompt, result.SpokenPrompt?.Text);
        Assert.Equal(1, languageChangeCallCount);
        Assert.Null(observedLanguageTarget);
    }

    [Fact]
    public async Task ProcessPendingLanguageTargetAsync_WithCancel_CompletesImmediately()
    {
        var router = CreateRouter();
        var context = CreateTurnContext();

        var result = await router.ProcessPendingLanguageTargetAsync(
            context,
            "abbrechen",
            CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Completed, result.NextPhase);
        Assert.Equal(SelectionDialogCompletionReason.UserCancelled, result.CompletionReason);
        Assert.False(result.ExpectsLanguageTarget);
        Assert.Equal(SelectionDialogCandidateTransitionKind.TerminalClearance, result.CandidateTransition.Kind);
    }

    private static FormsCatalogDialogIntentRouter CreateRouter(
        Func<FormsCatalogDialogTurnContext, string?, CancellationToken, Task<FormsCatalogIntentHandlingResult>>?
            handleLanguageChangeAsync = null)
        => new(
            CatalogIntentParserFixtures.CreateParser(),
            handleLanguageChangeAsync ?? ((_, _, _) => Task.FromResult(new FormsCatalogIntentHandlingResult(
                SelectionDialogPhase.Listening,
                SelectionDialogCandidateTransition<ApplicationInfo>.Preserve(),
                SpokenPrompt: null))));

    private static FormsCatalogDialogTurnContext CreateTurnContext()
        => CreateSearchTurnContext(
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsIntro, ("de", "Gefunden: {{count}} Treffer fuer {{query}}.")),
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsItem, ("de", "Nummer {{number}}: {{name}}.")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("de", "Sagen Sie die Nummer oder den Namen.")));

    private static FormsCatalogDialogTurnContext CreateTurnContextWithModeledHelpPrompt(PolitenessLevel politenessLevel)
        => FormsCatalogIntentRoutingFixture.CreateTurnContext(
            [CreatePrompt(
                CatalogDialogPromptIds.AppHelp,
                ("de@formal", "Sagen Sie alle Anwendungen, Suche nach, Name, Nummer, wiederholen oder abbrechen."),
                ("de@informal", "Sag alle Anwendungen, Suche nach, Name, Nummer, wiederholen oder abbrechen."),
                ("en", "Say all applications, search for, name, number, repeat or cancel."))],
            politenessLevel,
            promptContext => CatalogPromptComposer.BuildTextSelectionPrompt(
                promptContext, CatalogDialogPromptIds.AppHelp, "de", politenessLevel));
}
