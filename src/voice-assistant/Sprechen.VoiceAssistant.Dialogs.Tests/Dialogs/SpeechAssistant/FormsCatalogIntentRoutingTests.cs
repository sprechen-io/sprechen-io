using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogIntentRoutingFixture;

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
        var route = new FormsCatalogSearchIntentRoute(new ApplicationMatcher());
        var context = CreateSearchTurnContext();

        var result = route.Route(
            context,
            new FormsCatalogIntentResult(FormsCatalogIntent.Search, Query: "missing"));

        Assert.Equal(SelectionDialogPhase.Listening, result.NextPhase);
        Assert.Equal(SelectionDialogCandidateTransitionKind.Preservation, result.CandidateTransition.Kind);
        Assert.NotNull(result.SpokenPrompt);
    }
}
