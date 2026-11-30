using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserSpellingTests
{
    [Fact]
    public void TryParseInput_WithSpellingPreferredMode_ParsesLetterByLetter()
    {
        AssertSpellingParse("a wie anton b wie berta drei", "ab3");
    }

    [Fact]
    public void TryParseInput_WithSpellingPreferredModeAndCode_NormalizesCode()
    {
        AssertSpellingParse("alpha bindestrich bravo drei", "ab3", codeStyle: true);
    }

    [Fact]
    public void TryParseInput_WithPreferAsciiDiacriticsStrategy_ConvertsSpellingOutput()
    {
        AssertSpellingParse("o mit umlaut", "oe", DiacriticsStrategies.PreferAscii);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_ConvertsAeToUmlaut()
    {
        AssertSpellingParse("a e", "\u00E4", DiacriticsStrategies.PreferDiacritics);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_ConvertsMuellerToMuellerWithUmlaut()
    {
        AssertSpellingParse("m u e l l e r", "m\u00FCller", DiacriticsStrategies.PreferDiacritics);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_ConvertsSchroederToOeWithUmlaut()
    {
        AssertSpellingParse("s c h r o e d e r", "schr\u00F6der", DiacriticsStrategies.PreferDiacritics);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_PreservesQueue()
    {
        AssertSpellingParse("q u e u e", "queue", DiacriticsStrategies.PreferDiacritics);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_PreservesBoeing()
    {
        AssertSpellingParse("b o e i n g", "boeing", DiacriticsStrategies.PreferDiacritics);
    }

    private static void AssertSpellingParse(
        string transcript,
        string expected,
        string diacriticsStrategy = DiacriticsStrategies.Preserve,
        bool codeStyle = false)
    {
        var parser = CreateParser("de", diacriticsStrategy);

        var result = parser.TryParseInput(
            codeStyle,
            ValueTypeKinds.String,
            transcript,
            [],
            [InputModes.Spelling],
            out var value);

        Assert.True(result);
        Assert.Equal(expected, value);
    }
}
