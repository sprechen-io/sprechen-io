using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogIntentParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogIntentParserTestCollection.Name)]
public sealed class FormsCatalogIntentParserConfirmationTests
{
    internal readonly IFormsCatalogIntentParser _parser = CreateParser();

    [Theory]
    [InlineData("ja")]
    [InlineData("Ja")]
    [InlineData("jawohl")]
    [InlineData("genau")]
    [InlineData("richtig")]
    [InlineData("korrekt")]
    [InlineData("ok")]
    [InlineData("okay")]
    public void Parse_German_ConfirmYes_ReturnsConfirmYesIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.ConfirmYes, result.Intent);
    }

    [Theory]
    [InlineData("nein")]
    [InlineData("Nein")]
    [InlineData("falsch")]
    [InlineData("nicht richtig")]
    public void Parse_German_ConfirmNo_ReturnsConfirmNoIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.ConfirmNo, result.Intent);
    }

    [Theory]
    [InlineData("yes")]
    [InlineData("Yeah")]
    [InlineData("correct")]
    [InlineData("right")]
    [InlineData("ok")]
    public void Parse_English_ConfirmYes_ReturnsConfirmYesIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.ConfirmYes, result.Intent);
    }

    [Theory]
    [InlineData("no")]
    [InlineData("nope")]
    [InlineData("wrong")]
    [InlineData("incorrect")]
    public void Parse_English_ConfirmNo_ReturnsConfirmNoIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.ConfirmNo, result.Intent);
    }

    [Theory]
    [InlineData("  ja  ", "de", FormsCatalogIntent.ConfirmYes)]
    [InlineData("  YES  ", "en", FormsCatalogIntent.ConfirmYes)]
    public void Parse_WhitespaceAndCase_HandlesCorrectly(string input, string isoCode, FormsCatalogIntent expectedIntent)
    {
        var result = _parser.Parse(Catalog, input, isoCode, PolitenessLevel.Formal);

        Assert.Equal(expectedIntent, result.Intent);
    }

    [Fact]
    public void Parse_UnsupportedLanguage_FallsBackToCatalogDefaultLanguage()
    {
        var result = _parser.Parse(Catalog, "ja", "pt", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.ConfirmYes, result.Intent);
    }

    [Fact]
    public void Parse_English_WordBoundaryMatching_FindsSecondOccurrence()
    {
        var result = _parser.Parse(Catalog, "look ok", "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.ConfirmYes, result.Intent);
    }
}
