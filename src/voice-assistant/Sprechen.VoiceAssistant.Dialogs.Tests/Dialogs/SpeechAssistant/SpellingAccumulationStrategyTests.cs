using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SpellingAccumulationScenario;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SpellingCaptureScript;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft das Sammeln und Korrigieren buchstabierter Blöcke.
/// </summary>
[Collection(nameof(SpellingAccumulationStrategyTests))]
public sealed class SpellingAccumulationStrategyTests
{
    [Fact]
    public async Task Accumulate_AcrossTurns_FinalizesOnSecondConsecutiveSilence_AndAggregatesLowestConfidence()
    {
        var capture = new SpellingCaptureScript(
            ("Martha", 80),
            ("Anton", 90),
            ("Richard", 70),
            ("Kaufmann", 95),
            ("Ulrich", 60),
            ("Samuel", 85),
            Silence,
            Silence);

        var result = await RunAsync(capture);

        Assert.True(result.HasCapturedTranscript);
        Assert.Equal("markus", result.CapturedTranscript);
        Assert.Equal(60, result.AggregatedConfidencePercent);
    }

    [Fact]
    public async Task Accumulate_PassesTheContextIsoCodeToTheTranscriptParser()
    {
        // Der Parser benötigt die Sitzungssprache zur Auswahl seines Buchstabierwortschatzes.
        var capture = new SpellingCaptureScript(("Martha", 80), ("Anton", 90), Silence, Silence);
        var parser = CreateLetterParserMock();

        await RunAsync(capture, parser: parser.Object, isoCode: "fr");

        parser.Verify(
            p => p.ParseSpelling("fr", It.IsAny<string>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task RemoveLastCharacter_Command_DropsTheLastBlock()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), ("Berta", 90), ("zurück", 90), Silence, Silence);

        var result = await RunAsync(capture);

        Assert.Equal("a", result.CapturedTranscript);
    }

    [Fact]
    public async Task RemoveLastBlock_Command_DropsTheLastCapturedBlock()
    {
        var capture = new SpellingCaptureScript(
            ("AntonBerta", 90),
            ("Cesar", 90),
            ("letzten Block löschen", 90),
            Silence,
            Silence);

        var result = await RunAsync(capture);

        Assert.Equal("ab", result.CapturedTranscript);
    }

    [Fact]
    public async Task ClearBuffer_Command_EmptiesEverything()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), ("alles löschen", 90), ("Dora", 90), Silence, Silence);

        var result = await RunAsync(capture);

        Assert.Equal("d", result.CapturedTranscript);
    }
}
