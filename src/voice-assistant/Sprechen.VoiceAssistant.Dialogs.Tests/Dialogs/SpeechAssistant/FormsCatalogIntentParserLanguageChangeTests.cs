using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogIntentParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogIntentParserTestCollection.Name)]
public sealed class FormsCatalogIntentParserLanguageChangeTests
{
    internal readonly IFormsCatalogIntentParser _parser = CreateParser();

    [Theory]
    [InlineData("de", "sprache wechseln")]
    [InlineData("en", "change language")]
    [InlineData("fr", "changer de langue")]
    [InlineData("es", "cambiar idioma")]
    [InlineData("it", "cambia lingua")]
    public void Parse_ChangeLanguage_ReturnsChangeLanguageIntent(string isoCode, string input)
    {
        var result = _parser.Parse(Catalog, input, isoCode, PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.ChangeLanguage, result.Intent);
        Assert.Null(result.LanguageArgument);
    }

    [Theory]
    [InlineData("de", "sprache wechseln englisch", "englisch")]
    [InlineData("en", "change language german", "german")]
    public void Parse_ChangeLanguagePrefix_ReturnsChangeLanguageIntentWithLanguageArgument(
        string isoCode,
        string input,
        string expectedLanguageArgument)
    {
        var result = _parser.Parse(Catalog, input, isoCode, PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.ChangeLanguage, result.Intent);
        Assert.Equal(expectedLanguageArgument, result.LanguageArgument);
    }
}
