using Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;
using Xunit;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(PhoneticSpellOutRendererDriftGuardTests))]
public sealed class PhoneticSpellOutRendererCharacterTests
{
    [Fact]
    public void Render_PerLanguage_IsTotalOverDigitsAndPunctuation()
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        // Die Ausgabe nennt für die Ziffer ihr Zahlwort und für den Punkt den modellierten Zeichennamen.
        var rendered = renderer.Render("A1.", "de");

        Assert.Equal("großes A wie Anton. 1 wie eins. Punkt", rendered);
    }

    [Theory]
    [InlineData("de", "großes A wie Anton. Punkt. großes B wie Berta. At-Zeichen. großes C wie Caesar. Bindestrich. Unterstrich")]
    [InlineData("en", "capital A for Alpha. dot. capital B for Bravo. at sign. capital C for Charlie. dash. underscore")]
    [InlineData("fr", "majuscule A comme Alpha. point. majuscule B comme Bravo. arobase. majuscule C comme Charlie. tiret. tiret bas")]
    [InlineData("es", "mayúscula A como Alpha. punto. mayúscula B como Bravo. arroba. mayúscula C como Charlie. guion. guion bajo")]
    [InlineData("it", "maiuscola A come Alpha. punto. maiuscola B come Bravo. chiocciola. maiuscola C come Charlie. trattino. trattino basso")]
    public void Render_PerLanguage_NamesModeledTechnicalCharacters(string isoCode, string expected)
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        Assert.Equal(expected, renderer.Render("A.B@C-_", isoCode));
    }

    [Fact]
    public void Render_SupplementaryAndCombiningSequences_RemainOutsideSemanticCharacterGuarantee()
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        Assert.Equal("\U00010400", renderer.Render("\U00010400", "en"));
        Assert.Equal("E for Echo. \u0301", renderer.Render("e\u0301", "en"));
    }

    [Theory]
    [InlineData("ω")]
    [InlineData("é")]
    public void Render_UnmodeledBmpLetter_PreservesRawCharacter(string value)
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        Assert.Equal(value, renderer.Render(value, "en"));
    }

    [Fact]
    public void Render_IsTotalOverUnknownCharacters()
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        var rendered = renderer.Render("A1?", "de");

        Assert.Equal("großes A wie Anton. 1 wie eins. ?", rendered);
    }

    [Fact]
    public void Render_WhenValueEmpty_ReturnsEmpty()
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        Assert.Equal(string.Empty, renderer.Render("   ", "de"));
    }
}
