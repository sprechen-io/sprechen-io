using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogIntentParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogIntentParserTestCollection.Name)]
public sealed class FormsCatalogIntentParserSelectionTests
{
    internal readonly IFormsCatalogIntentParser _parser = CreateParser();

    [Fact]
    public void Parse_WhenGermanNumberPrefix_ReturnsNumberSelection()
    {
        var result = _parser.Parse(Catalog, "Nummer 3", "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.SelectByNumber, result.Intent);
        Assert.Equal(3, result.Number);
    }

    [Fact]
    public void Parse_WhenEnglishNumberPrefix_ReturnsNumberSelection()
    {
        var result = _parser.Parse(Catalog, "Number 3", "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.SelectByNumber, result.Intent);
        Assert.Equal(3, result.Number);
    }

    [Fact]
    public void Parse_WhenGermanNumberWordWithUmlaut_ReturnsNumberSelection()
    {
        var result = _parser.Parse(Catalog, "funf", "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.SelectByNumber, result.Intent);
        Assert.Equal(5, result.Number);
    }

    [Theory]
    [InlineData("eins", 1)]
    [InlineData("zwei", 2)]
    [InlineData("drei", 3)]
    [InlineData("vier", 4)]
    [InlineData("sechs", 6)]
    [InlineData("sieben", 7)]
    [InlineData("acht", 8)]
    [InlineData("neun", 9)]
    [InlineData("zehn", 10)]
    [InlineData("erste", 1)]
    [InlineData("zweite", 2)]
    [InlineData("dritte", 3)]
    [InlineData("Nummer 1", 1)]
    [InlineData("Nummer 2", 2)]
    [InlineData("nummer 3", 3)]
    [InlineData("1", 1)]
    [InlineData("2", 2)]
    public void Parse_German_SelectByNumber_ReturnsSelectByNumberIntent(string input, int expectedNumber)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.SelectByNumber, result.Intent);
        Assert.Equal(expectedNumber, result.Number);
    }

    [Theory]
    [InlineData("one", 1)]
    [InlineData("two", 2)]
    [InlineData("three", 3)]
    [InlineData("first", 1)]
    [InlineData("second", 2)]
    [InlineData("number 1", 1)]
    [InlineData("Number 2", 2)]
    public void Parse_English_SelectByNumber_ReturnsSelectByNumberIntent(string input, int expectedNumber)
    {
        var result = _parser.Parse(Catalog, input, "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.SelectByNumber, result.Intent);
        Assert.Equal(expectedNumber, result.Number);
    }

    [Theory]
    [InlineData("Kurzformular")]
    [InlineData("Short form")]
    [InlineData("My custom application")]
    public void Parse_UnknownInput_ReturnsUnknownIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Unknown, result.Intent);
        Assert.Equal(input, result.TargetName);
    }

    [Theory]
    [InlineData("look")]
    [InlineData("someone")]
    public void Parse_English_SubstringDoesNotTriggerIntent(string input)
    {
        var result = _parser.Parse(Catalog, input, "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Unknown, result.Intent);
        Assert.Equal(input, result.TargetName);
    }

    [Fact]
    public void Parse_German_NumberWordInsideAnotherWord_DoesNotSelectByNumber()
    {
        var result = _parser.Parse(Catalog, "meine", "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Unknown, result.Intent);
        Assert.Equal("meine", result.TargetName);
    }
}
