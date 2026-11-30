using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.DigitsAccumulationScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(DigitsAccumulationStrategyTests))]
public sealed class DigitsAccumulationRepairCommandTests
{
    // Der Telemetrie-Mock unterscheidet einen Löschbefehl von einer abgelehnten Eingabe.
    // Nur so ist belegt, dass die Befehls-Konfidenz und nicht bloß eine ungültige Eingabe ausgeschlossen wird.
    [Fact]
    public async Task CommandOnlyInitialTurn_DoesNotContributeItsConfidence()
    {
        var run = await RunAsync(
            Captures(("eins", 90), Silence, Silence),
            initialTranscript: "letzten block löschen",
            initialConfidence: 30,
            trackRepairs: true);

        Assert.Equal("1", run.Result.CapturedTranscript);
        Assert.Equal(90, run.Result.AggregatedConfidencePercent);
        // Das Löschen im leeren Puffer meldet NoValue, nicht UnrecognizedBlock.
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                DigitsWorkflowRepairEventCodes.NoValue),
            Times.Once);
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                DigitsWorkflowRepairEventCodes.UnrecognizedBlock),
            Times.Never);
    }

    [Fact]
    public async Task CommandTurn_DoesNotLowerTheAggregate()
    {
        var result = await RunAsync(
            Captures(("letzten block löschen", 10), ("zwei", 85), Silence, Silence),
            initialTranscript: "eins",
            initialConfidence: 90);

        Assert.Equal("2", result.CapturedTranscript);
        Assert.Equal(85, result.AggregatedConfidencePercent);
    }

    // Ein verkürzter Block stammt weiterhin aus derselben Erkennung und behält deren Konfidenz.
    // Eine eigene Konfidenz pro Ziffer wurde nicht gemeldet und darf nicht erfunden werden.
    [Fact]
    public async Task RemoveLastDigit_ShortenedBlockKeepsItsUtteranceConfidence()
    {
        var result = await RunAsync(
            Captures(("ziffer zurück", 95), Silence, Silence),
            initialTranscript: "eins zwei",
            initialConfidence: 90);

        Assert.Equal("1", result.CapturedTranscript);
        Assert.Equal(90, result.AggregatedConfidencePercent);
    }

    [Fact]
    public async Task RemoveLastDigit_EmptiedBlockDropsItsConfidence()
    {
        var result = await RunAsync(
            Captures(("zwei", 40), ("ziffer zurück", 95), Silence, Silence),
            initialTranscript: "eins",
            initialConfidence: 90);

        Assert.Equal("1", result.CapturedTranscript);
        Assert.Equal(90, result.AggregatedConfidencePercent);
    }

    // Erneutes Diktieren ersetzt den alten Block samt Konfidenz 40 durch den neuen mit Konfidenz 85.
    [Fact]
    public async Task RedictateLastBlock_ReplacesTheBlocksConfidence()
    {
        var result = await RunAsync(
            Captures(("zwei", 40), ("block neu diktieren", 95), ("drei", 85), Silence, Silence),
            initialTranscript: "eins",
            initialConfidence: 90);

        Assert.Equal("13", result.CapturedTranscript);
        Assert.Equal(85, result.AggregatedConfidencePercent);
    }

    // Der Wiederholungsbefehl fügt keinen Block hinzu. Seine Konfidenz 99 trägt deshalb nicht bei.
    [Fact]
    public async Task ReadbackCommandTurn_DoesNotContributeItsConfidence()
    {
        var run = await RunAsync(
            Captures(("block wiederholen", 99), ("zwei", 85), Silence, Silence),
            initialTranscript: "eins",
            initialConfidence: 90,
            trackRepairs: true);

        Assert.Equal("12", run.Result.CapturedTranscript);
        Assert.Equal(85, run.Result.AggregatedConfidencePercent);
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                DigitsWorkflowRepairEventCodes.ReadbackDigits),
            Times.Once);
    }
}
