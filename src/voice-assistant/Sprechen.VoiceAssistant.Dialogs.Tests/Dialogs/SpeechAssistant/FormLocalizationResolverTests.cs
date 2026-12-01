using Sprechen.Mda.Contracts.V1;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormLocalizationResolverTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormLocalizationResolverTests))]
public sealed class FormLocalizationResolverTests
{
    [Fact]
    public void ResolveText_WhenTextIsNull_ReturnsFallback()
    {
        var resolver = CreateResolver("de");

        var result = resolver.ResolveText(null, fallback: "fallback text");

        Assert.Equal("fallback text", result);
    }

    [Fact]
    public void ResolveText_WhenTextIsNullAndFallbackIsNull_ReturnsEmptyString()
    {
        var resolver = CreateResolver("de");

        var result = resolver.ResolveText(null, fallback: null);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void ResolveText_WhenRequestedLanguageExists_ReturnsRequestedLanguage()
    {
        var resolver = CreateResolver("de");
        var text = CreateLocalizedText("Hallo", "Hello");

        var result = resolver.ResolveText(text, fallback: "default");

        Assert.Equal("Hallo", result);
    }

    [Fact]
    public void ResolveText_WhenRequestedLanguageNotExists_ReturnsDefaultLanguage()
    {
        var resolver = CreateResolver("fr");
        var text = CreateLocalizedText("Hallo", "Hello");

        var result = resolver.ResolveText(text, fallback: "default");

        Assert.Equal("Hallo", result); // Rückfall auf die Standardsprache Deutsch.
    }

    [Fact]
    public void ResolveText_WhenNoMatchingLanguage_ReturnsFallback()
    {
        var resolver = CreateResolver("it", strictLocalization: true);
        var text = CreateLocalizedText(de: null, en: null); // Leere Sammlung lokalisierter Texte.

        var result = resolver.ResolveText(text, fallback: "fallback");

        Assert.Equal("fallback", result);
    }

    [Fact]
    public void ResolveText_WhenTextIsEmpty_ReturnsFallback()
    {
        var resolver = CreateResolver("de");
        var text = CreateLocalizedText("", "");

        var result = resolver.ResolveText(text, fallback: "fallback");

        Assert.Equal("fallback", result);
    }

    [Fact]
    public void ResolveText_WhenTextHasWhitespace_ReturnsTrimed()
    {
        var resolver = CreateResolver("de");
        var text = CreateLocalizedText("  Hallo  ", "Hello");

        var result = resolver.ResolveText(text, fallback: "default");

        Assert.Equal("Hallo", result);
    }


    private static LocalizedText CreateLocalizedText(string? de, string? en)
    {
        var text = new LocalizedText();
        if (de != null)
        {
            text["de"] = de;
        }
        if (en != null)
        {
            text["en"] = en;
        }
        return text;
    }
}
