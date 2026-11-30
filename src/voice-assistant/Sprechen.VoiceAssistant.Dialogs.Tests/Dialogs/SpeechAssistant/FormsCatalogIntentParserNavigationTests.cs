using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogIntentParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogIntentParserTestCollection.Name)]
public sealed class FormsCatalogIntentParserNavigationTests
{
    internal readonly IFormsCatalogIntentParser _parser = CreateParser();

    [Theory]
    [InlineData("Ubersicht", "de")]
    [InlineData("uebersicht", "de")]
    public void Parse_WhenGermanListCommandWithUmlauts_ReturnsList(string transcript, string isoCode)
    {
        var result = _parser.Parse(Catalog, transcript, isoCode, PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.List, result.Intent);
    }

    [Theory]
    [InlineData("Zuruck", "de")]
    [InlineData("zurück", "de")]
    public void Parse_WhenGermanCancelCommandWithUmlauts_ReturnsCancel(string transcript, string isoCode)
    {
        var result = _parser.Parse(Catalog, transcript, isoCode, PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Cancel, result.Intent);
    }

    [Theory]
    [InlineData("abbrechen")]
    [InlineData("beenden")]
    [InlineData("stopp")]
    public void Parse_German_Cancel_ReturnsCancelIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Cancel, result.Intent);
    }

    [Theory]
    [InlineData("hilfe")]
    [InlineData("Hilfe")]
    [InlineData("was kann ich sagen")]
    [InlineData("optionen")]
    public void Parse_German_Help_ReturnsHelpIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Help, result.Intent);
    }

    [Theory]
    [InlineData("alle anwendungen")]
    [InlineData("was gibt es")]
    [InlineData("zeige mir alles")]
    [InlineData("liste")]
    [InlineData("welche anwendungen gibt es")]
    [InlineData("welche anwendung gibt es noch")]
    [InlineData("die anwendungen")]
    public void Parse_German_List_ReturnsListIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.List, result.Intent);
    }

    [Fact]
    public void Parse_WhenObjectBearingReReadRequest_RoutesToListNotRepeat()
    {
        // Eine ausdrücklich angeforderte Anwendungsliste wird als List eingeordnet, damit eine vorherige Fehlermeldung nicht erneut angefordert wird.

        var result = _parser.Parse(
            Catalog,
            "Wiederhole noch mal die Anwendung",
            "de",
            PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.List, result.Intent);
    }

    [Theory]
    [InlineData("wiederholen")]
    [InlineData("nochmal")]
    [InlineData("wie bitte")]
    // Ohne genanntes Objekt bleiben diese Äußerungen dem Wiederholungsbefehl zugeordnet.
    [InlineData("wiederhole")]
    [InlineData("noch mal")]
    [InlineData("wie war das")]
    public void Parse_German_Repeat_ReturnsRepeatIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Repeat, result.Intent);
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("back")]
    [InlineData("quit")]
    [InlineData("stop")]
    public void Parse_English_Cancel_ReturnsCancelIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Cancel, result.Intent);
    }

    [Theory]
    [InlineData("help")]
    [InlineData("what can I say")]
    [InlineData("options")]
    public void Parse_English_Help_ReturnsHelpIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Help, result.Intent);
    }

    [Theory]
    [InlineData("all applications")]
    [InlineData("show me")]
    [InlineData("list")]
    [InlineData("what is available")]
    public void Parse_English_List_ReturnsListIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.List, result.Intent);
    }
}
