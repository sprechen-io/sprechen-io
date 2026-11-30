using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmationValuePresenterData;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmationValuePresenterFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandConfirmationValuePresenterTests))]
public sealed class FormVoiceCommandConfirmationValuePresenterRenderingTests
{
    [Theory]
    [InlineData("de", "Berta", "Ludwig", "Anton", "Ulrich")]
    [InlineData("en", "Bravo", "Lima", "Alpha", "Uniform")]
    [InlineData("fr", "Bravo", "Lima", "Alpha", "Uniform")]
    [InlineData("es", "Bravo", "Lima", "Alpha", "Uniform")]
    [InlineData("it", "Bravo", "Lima", "Alpha", "Uniform")]
    public async Task BuildAsync_WhenSpellingModeAndRendererInjected_ReadsValueBackPhonetically(
        string isoCode,
        string firstWord,
        string secondWord,
        string thirdWord,
        string fourthWord)
    {
        // Buchstabierte Werte mit den modellierten Buchstabierwörtern der
        // Sitzungssprache aufbereiten. Die tatsächliche Aussprache wird hier nicht geprüft.
        var result = await BuildWithSpellOutAllowedAsync(
            CreateField(InputMode.Spelling, speakValueInConfirmation: true),
            capturedValue: "blau",
            fallback: "fallback",
            isoCode: isoCode);

        Assert.Contains(firstWord, result.Value);
        Assert.Contains(secondWord, result.Value);
        Assert.Contains(thirdWord, result.Value);
        Assert.Contains(fourthWord, result.Value);
        Assert.DoesNotContain("B L A U", result.Value);
        Assert.True(result.IncludesValue);
    }

    [Fact]
    public async Task BuildAsync_WhenNotSpellingMode_RendererDoesNotSpellOutWholeWordValue()
    {
        var result = await BuildWithSpellOutAllowedAsync(
            CreateField(InputMode.Voice, speakValueInConfirmation: true),
            capturedValue: "Markus",
            fallback: "fallback");

        Assert.Equal("Markus", result.Value);
        Assert.DoesNotContain("wie", result.Value);
        Assert.True(result.IncludesValue);
    }

    [Theory]
    [InlineData("de", "Anton", "Berta", "Caesar")]
    [InlineData("en", "Alpha", "Bravo", "Charlie")]
    [InlineData("fr", "Alpha", "Bravo", "Charlie")]
    [InlineData("es", "Alpha", "Bravo", "Charlie")]
    [InlineData("it", "Alpha", "Bravo", "Charlie")]
    public async Task BuildAsync_WhenFreeTextValueIsDictatedLetterRun_ReadsBackPhonetically(
        string isoCode,
        string firstWord,
        string secondWord,
        string thirdWord)
    {
        // Eine gespeicherte Folge von Großbuchstaben auch außerhalb des
        // Buchstabiermodus mit den modellierten Buchstabierwörtern aufbereiten.
        var result = await BuildWithSpellOutAllowedAsync(
            CreateField(InputMode.Voice, speakValueInConfirmation: true),
            capturedValue: "ABC",
            fallback: "fallback",
            isoCode: isoCode);

        Assert.Contains(firstWord, result.Value);
        Assert.Contains(secondWord, result.Value);
        Assert.Contains(thirdWord, result.Value);
        Assert.DoesNotContain("ABC", result.Value, StringComparison.Ordinal);
        Assert.True(result.IncludesValue);
    }

    [Fact]
    public async Task BuildAsync_WhenFreeTextValueIsOrdinaryWord_IsSpokenUnchanged()
    {
        // Ein gemischt geschriebenes Wort soll von der Erkennung reiner
        // Großbuchstabenfolgen nicht betroffen sein.
        var result = await BuildWithSpellOutAllowedAsync(
            CreateField(InputMode.Voice, speakValueInConfirmation: true),
            capturedValue: "Berlin",
            fallback: "fallback");

        Assert.Equal("Berlin", result.Value);
        Assert.DoesNotContain("wie", result.Value);
        Assert.True(result.IncludesValue);
    }

    [Fact]
    public async Task BuildAsync_WhenSpellingModeValueHasUncoveredCharacters_FallsBackWithoutCrashing()
    {
        var result = await BuildWithSpellOutAllowedAsync(
            CreateField(InputMode.Spelling, speakValueInConfirmation: true),
            capturedValue: "a1",
            fallback: "fallback",
            isoCode: "de");

        Assert.Equal("A wie Anton. 1 wie eins", result.Value);
        Assert.True(result.IncludesValue);
    }

    [Fact]
    public void ConfirmationFormatting_RuntimeShape_HasNoStaticFormatterOrCompatibilityHandlerOverload()
    {
        Assert.False(typeof(FormConfirmationReadbackValueFormatter).IsAbstract);
        Assert.Null(typeof(FormConfirmationReadbackValueFormatter).GetMethod(
            "Format",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static));

        var presenterCtor = typeof(FormVoiceCommandConfirmationValuePresenter).GetConstructors().Single();
        Assert.Equal(typeof(IPhoneticSpellOutRenderer), presenterCtor.GetParameters()[1].ParameterType);
        Assert.False(presenterCtor.GetParameters()[1].HasDefaultValue);

        var handlerCtors = typeof(FormVoiceCommandConfirmationHandler).GetConstructors(
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.Single(handlerCtors);
        Assert.Equal(5, handlerCtors[0].GetParameters().Length);

        var rendererMethods = typeof(IPhoneticSpellOutRenderer).GetMethods();
        Assert.Equal(["Render"], rendererMethods.Select(method => method.Name).ToArray());
        Assert.Equal(2, rendererMethods[0].GetParameters().Length);
    }
}
