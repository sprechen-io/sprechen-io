using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserSpellingTests
{
    [Fact]
    public void TryParseInput_WithSpellingPreferredMode_ParsesLetterByLetter()
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(
            false,
            ValueTypeKinds.String,
            "a wie anton b wie berta drei",
            [],
            [InputModes.Spelling],
            out var value);

        Assert.True(result);
        Assert.Equal("ab3", value);
    }

    [Fact]
    public void TryParseInput_WithSpellingPreferredModeAndCode_NormalizesCode()
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(
            true,
            ValueTypeKinds.String,
            "alpha bindestrich bravo drei",
            [],
            [InputModes.Spelling],
            out var value);

        Assert.True(result);
        Assert.Equal("ab3", value);
    }

    [Fact]
    public void TryParseInput_WithPreferAsciiDiacriticsStrategy_ConvertsSpellingOutput()
    {
        var parser = CreateParser("de", DiacriticsStrategies.PreferAscii);

        var result = parser.TryParseInput(
            false,
            ValueTypeKinds.String,
            "o mit umlaut",
            [],
            [InputModes.Spelling],
            out var value);

        Assert.True(result);
        Assert.Equal("oe", value);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_ConvertsAeToUmlaut()
    {
        var parser = CreateParser("de", DiacriticsStrategies.PreferDiacritics);

        var result = parser.TryParseInput(
            false,
            ValueTypeKinds.String,
            "a e",
            [],
            [InputModes.Spelling],
            out var value);

        Assert.True(result);
        Assert.Equal("\u00E4", value);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_ConvertsMuellerToMuellerWithUmlaut()
    {
        var parser = CreateParser("de", DiacriticsStrategies.PreferDiacritics);

        var result = parser.TryParseInput(
            false,
            ValueTypeKinds.String,
            "m u e l l e r",
            [],
            [InputModes.Spelling],
            out var value);

        Assert.True(result);
        Assert.Equal("m\u00FCller", value);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_ConvertsSchroederToOeWithUmlaut()
    {
        var parser = CreateParser("de", DiacriticsStrategies.PreferDiacritics);

        var result = parser.TryParseInput(
            false,
            ValueTypeKinds.String,
            "s c h r o e d e r",
            [],
            [InputModes.Spelling],
            out var value);

        Assert.True(result);
        Assert.Equal("schr\u00F6der", value);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_PreservesQueue()
    {
        var parser = CreateParser("de", DiacriticsStrategies.PreferDiacritics);

        var result = parser.TryParseInput(
            false,
            ValueTypeKinds.String,
            "q u e u e",
            [],
            [InputModes.Spelling],
            out var value);

        Assert.True(result);
        Assert.Equal("queue", value);
    }

    [Fact]
    public void TryParseInput_WithPreferDiacriticsStrategy_PreservesBoeing()
    {
        var parser = CreateParser("de", DiacriticsStrategies.PreferDiacritics);

        var result = parser.TryParseInput(
            false,
            ValueTypeKinds.String,
            "b o e i n g",
            [],
            [InputModes.Spelling],
            out var value);

        Assert.True(result);
        Assert.Equal("boeing", value);
    }
}
