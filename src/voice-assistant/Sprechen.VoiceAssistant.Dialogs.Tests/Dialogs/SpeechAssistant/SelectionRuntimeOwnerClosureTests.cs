using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionRuntimeOwnerClosureFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SelectionRuntimeOwnerClosureTests
{
    [Fact]
    public void FormSelectionCancellationReasonMapper_WhenNoItemsAvailable_ReturnsNoFormsAvailable()
    {
        var mapper = new FormSelectionCancellationReasonMapper();

        var result = mapper.Map(SelectionDialogCompletionReason.NoItemsAvailable);

        Assert.Equal(DialogCancellationReason.NoFormsAvailable, result);
    }

    [Theory]
    [InlineData(SelectionDialogCompletionReason.CaptureFaultBudgetExhausted, DialogCancellationReason.CaptureFaultBudgetExhausted)]
    [InlineData(SelectionDialogCompletionReason.ConfirmationVerificationFailed, DialogCancellationReason.ConfirmationVerificationFailed)]
    [InlineData(SelectionDialogCompletionReason.ConfirmationRepairExhausted, DialogCancellationReason.ConfirmationRepairExhausted)]
    public void FormSelectionCancellationReasonMapper_WhenTypedTerminalProvided_MapsExactly(
        SelectionDialogCompletionReason completionReason,
        DialogCancellationReason expected)
    {
        var mapper = new FormSelectionCancellationReasonMapper();

        var result = mapper.Map(completionReason);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(SelectionDialogCompletionReason.CaptureFaultBudgetExhausted, DialogCancellationReason.CaptureFaultBudgetExhausted)]
    [InlineData(SelectionDialogCompletionReason.ConfirmationVerificationFailed, DialogCancellationReason.ConfirmationVerificationFailed)]
    [InlineData(SelectionDialogCompletionReason.ConfirmationRepairExhausted, DialogCancellationReason.ConfirmationRepairExhausted)]
    public void FormsCatalogCancellationReasonMapper_WhenTypedTerminalProvided_MapsExactly(
        SelectionDialogCompletionReason completionReason,
        DialogCancellationReason expected)
    {
        var result = FormsCatalogCancellationReasonMapper.Map(completionReason);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void SelectionDialogCompletionReason_PreservesExistingValuesAndUsesDistinctAdditiveValues()
    {
        Assert.Equal(0, (int)SelectionDialogCompletionReason.UserCancelled);
        Assert.Equal(2, (int)SelectionDialogCompletionReason.NoItemsAvailable);
        Assert.Equal(3, (int)SelectionDialogCompletionReason.RestartRequested);
        Assert.Equal(4, (int)SelectionDialogCompletionReason.CaptureFaultBudgetExhausted);
        Assert.Equal(5, (int)SelectionDialogCompletionReason.ConfirmationVerificationFailed);
        Assert.Equal(6, (int)SelectionDialogCompletionReason.ConfirmationRepairExhausted);

        var values = Enum.GetValues<SelectionDialogCompletionReason>().Select(static value => (int)value).ToArray();
        Assert.Equal(values.Length, values.Distinct().Count());
    }

    [Fact]
    public void DialogCancellationReason_PreservesExistingValuesAndUsesDistinctAdditiveValues()
    {
        Assert.Equal(0, (int)DialogCancellationReason.UserCancelled);
        Assert.Equal(2, (int)DialogCancellationReason.NoApplicationsAvailable);
        Assert.Equal(3, (int)DialogCancellationReason.NoFormsAvailable);
        Assert.Equal(4, (int)DialogCancellationReason.CaptureFaultBudgetExhausted);
        Assert.Equal(5, (int)DialogCancellationReason.ConfirmationVerificationFailed);
        Assert.Equal(6, (int)DialogCancellationReason.ConfirmationRepairExhausted);

        var values = Enum.GetValues<DialogCancellationReason>().Select(static value => (int)value).ToArray();
        Assert.Equal(values.Length, values.Distinct().Count());
    }

    [Fact]
    public async Task FormSelectionListeningInputRoute_WhenCommonIntentCompletes_CarriesCompletionReason()
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var session = new FormSelectionDialogSessionFactory(new UserLanguageState())
            .Create(catalog, "sample.catalog", "de", []);
        var route = new FormSelectionListeningInputRoute(
            new FormsCatalogIntentParser(new FormsCatalogIntentMatcher(), CatalogIntentParserFixtures.LanguageTargets, CatalogIntentParserFixtures.LanguageCatalog));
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

        var result = await route.ProcessAsync(
            session,
            intentHandler,
            "abbrechen",
            candidates,
            lastPrompt: null,
            CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Completed, result.NextPhase);
        Assert.Equal(SelectionDialogCompletionReason.UserCancelled, result.CompletionReason);
    }
}
