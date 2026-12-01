using Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;
using Xunit;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(PhoneticSpellOutRendererDriftGuardTests))]
public sealed class PhoneticSpellOutRendererLanguageTests
{
    [Theory]
    [InlineData("de", "großes B wie Berta. großes L wie Ludwig. großes A wie Anton. großes U wie Ulrich")]
    [InlineData("en", "capital B for Bravo. capital L for Lima. capital A for Alpha. capital U for Uniform")]
    [InlineData("fr", "majuscule B comme Bravo. majuscule L comme Lima. majuscule A comme Alpha. majuscule U comme Uniform")]
    [InlineData("es", "mayúscula B como Bravo. mayúscula L como Lima. mayúscula A como Alpha. mayúscula U como Uniform")]
    [InlineData("it", "maiuscola B come Bravo. maiuscola L come Lima. maiuscola A come Alpha. maiuscola U come Uniform")]
    public void Render_PerLanguage_PairsEachLetterWithItsSpellingWord(string isoCode, string expected)
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        var rendered = renderer.Render("BLAU", isoCode);

        Assert.Equal(expected, rendered);
    }

    [Theory]
    // Großbuchstaben erhalten einen sprachabhängigen Marker, damit sich Marta und marta in der vorgesehenen Sprachausgabe unterscheiden.
    [InlineData("de", "Marta", "großes M wie Martha. A wie Anton. R wie Richard. T wie Theodor. A wie Anton")]
    [InlineData("de", "marta", "M wie Martha. A wie Anton. R wie Richard. T wie Theodor. A wie Anton")]
    [InlineData("en", "Marta", "capital M for Mike. A for Alpha. R for Romeo. T for Tango. A for Alpha")]
    [InlineData("en", "marta", "M for Mike. A for Alpha. R for Romeo. T for Tango. A for Alpha")]
    public void Render_PerLanguage_MarksUppercaseLettersAudibly(string isoCode, string value, string expected)
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        var rendered = renderer.Render(value, isoCode);

        Assert.Equal(expected, rendered);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public void Render_PerLanguage_PacesElementsWithAFullStopNotAComma(string isoCode)
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        // Buchstabiersegmente sollen durch Satzpunkte getrennt werden.
        var rendered = renderer.Render("BLAU", isoCode);


        Assert.Contains(". ", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain(",", rendered);
    }

    [Fact]
    public void Render_PerLanguage_FallsBackToNatoForAnUnsupportedLanguage()
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        // Eine nicht unterstützte Sprache verwendet das internationale Alphabet mit englischem Verbindungswort und Großbuchstabenmarker.
        var rendered = renderer.Render("AB", "pt");

        Assert.Equal("capital A for Alpha. capital B for Bravo", rendered);
    }

    [Fact]
    public void Render_PerLanguage_NormalizesRegionTags()
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        Assert.Equal("capital A for Alpha. dot", renderer.Render("A.", "en-US"));
    }

    [Fact]
    public void Render_SpellsValuePhonetically()
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        var rendered = renderer.Render("Markus", "de");

        Assert.Equal("großes M wie Martha. A wie Anton. R wie Richard. K wie Kaufmann. U wie Ulrich. S wie Samuel", rendered);
    }
}
