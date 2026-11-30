using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogIntentParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogIntentParserTestCollection.Name)]
public sealed class FormsCatalogIntentParserQueryTests
{
    internal readonly IFormsCatalogIntentParser _parser = CreateParser();

    [Theory]
    [InlineData("suche nach Adresse", "adresse")]
    [InlineData("suche Formular", "formular")]
    [InlineData("finde Restaurant", "restaurant")]
    public void Parse_German_Search_ReturnsSearchIntentWithQuery(string input, string expectedQuery)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Search, result.Intent);
        Assert.Equal(expectedQuery, result.Query);
    }

    [Theory]
    [InlineData("beschreibe Kurzformular", "kurzformular")]
    [InlineData("was ist das erste", "das erste")]
    // Eine Beschreibungsanfrage darf nicht als Listenanfrage eingeordnet werden.
    [InlineData("beschreibe Formular", "formular")]
    public void Parse_German_Describe_ReturnsDescribeIntentWithTarget(string input, string expectedTarget)
    {
        var result = _parser.Parse(Catalog, input, "de", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Describe, result.Intent);
        Assert.Equal(expectedTarget, result.TargetName);
    }

    [Theory]
    [InlineData("search for address", "address")]
    [InlineData("find form", "form")]
    [InlineData("look for restaurant", "restaurant")]
    public void Parse_English_Search_ReturnsSearchIntentWithQuery(string input, string expectedQuery)
    {
        var result = _parser.Parse(Catalog, input, "en", PolitenessLevel.Formal);

        Assert.Equal(FormsCatalogIntent.Search, result.Intent);
        Assert.Equal(expectedQuery, result.Query);
    }
}
