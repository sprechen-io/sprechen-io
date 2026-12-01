using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Reihenfolge und Vollständigkeit der Sprachangebote.
/// </summary>
[Collection(nameof(SessionEntryAccentAndNegationTests))]
public sealed class SessionEntryLadderOrderTests
{
    [Theory]
    // Die Reihenfolge der Sprachangebote wird unabhängig vom ausführenden Ablauf geprüft.
    [InlineData("de", "de,en,fr,es,it")]
    [InlineData("en", "en,de,fr,es,it")]
    [InlineData("fr", "fr,de,en,es,it")]
    [InlineData("es", "es,de,en,fr,it")]
    [InlineData("it", "it,de,en,fr,es")]
    public void DieLeiterBeginntBeiDerSitzungssprache_UndFolgtSonstDemKatalog(string sessionIsoCode, string expected)
    {
        Assert.Equal(expected.Split(','), SessionEntryLadder.Order(sessionIsoCode));
        Assert.Equal(expected.Split(',')[1..], SessionEntryLadder.Others(sessionIsoCode));
    }

    [Fact]
    public void DieLeiterListetJedeSpracheGenauEinmal()
    {
        foreach (var sessionIsoCode in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            var order = SessionEntryLadder.Order(sessionIsoCode);

            Assert.Equal(VoiceInterfaceModelCatalog.SupportedLanguages.Count, order.Count);
            Assert.Equal(order.Count, order.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.Equal(
                VoiceInterfaceModelCatalog.SupportedLanguages.Order(StringComparer.Ordinal),
                order.Order(StringComparer.Ordinal));
        }
    }
}
