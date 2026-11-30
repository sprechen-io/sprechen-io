using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormsCatalogIntentParserTestFixture
{
    internal static readonly FormsCatalog Catalog = FormsCatalogIntentTestCatalog.Create();

    internal static IFormsCatalogIntentParser CreateParser()
        => new FormsCatalogIntentParser(
            new FormsCatalogIntentMatcher(),
            CatalogIntentParserFixtures.LanguageTargets,
            CatalogIntentParserFixtures.LanguageCatalog);
}
