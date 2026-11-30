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
            CapturesUntilSilence(("eins", 90)),
            initialTranscript: "letzten block löschen",
            initialConfidence: 30,
            trackRepairs: true);

        AssertCapturedDigits(run.Result, expectedDigits: "1", expectedConfidence: 90);
        // Das Löschen im leeren Puffer meldet NoValue, nicht UnrecognizedBlock.
        VerifyRepairAttempt(run.FormTelemetry, DigitsWorkflowRepairEventCodes.NoValue, Times.Once());
        VerifyRepairAttempt(run.FormTelemetry, DigitsWorkflowRepairEventCodes.UnrecognizedBlock, Times.Never());
    }

    [Fact]
    public async Task CommandTurn_DoesNotLowerTheAggregate()
    {
        var result = await RunAsync(
            CapturesUntilSilence(("letzten block löschen", 10), ("zwei", 85)),
            initialTranscript: "eins",
            initialConfidence: 90);

        AssertCapturedDigits(result, expectedDigits: "2", expectedConfidence: 85);
    }

    // Ein verkürzter Block stammt weiterhin aus derselben Erkennung und behält deren Konfidenz.
    // Eine eigene Konfidenz pro Ziffer wurde nicht gemeldet und darf nicht erfunden werden.
    [Fact]
    public async Task RemoveLastDigit_ShortenedBlockKeepsItsUtteranceConfidence()
    {
        var result = await RunAsync(
            CapturesUntilSilence(("ziffer zurück", 95)),
            initialTranscript: "eins zwei",
            initialConfidence: 90);

        AssertCapturedDigits(result, expectedDigits: "1", expectedConfidence: 90);
    }

    [Fact]
    public async Task RemoveLastDigit_EmptiedBlockDropsItsConfidence()
    {
        var result = await RunAsync(
            CapturesUntilSilence(("zwei", 40), ("ziffer zurück", 95)),
            initialTranscript: "eins",
            initialConfidence: 90);

        AssertCapturedDigits(result, expectedDigits: "1", expectedConfidence: 90);
    }

    // Erneutes Diktieren ersetzt den alten Block samt Konfidenz 40 durch den neuen mit Konfidenz 85.
    [Fact]
    public async Task RedictateLastBlock_ReplacesTheBlocksConfidence()
    {
        var result = await RunAsync(
            CapturesUntilSilence(("zwei", 40), ("block neu diktieren", 95), ("drei", 85)),
            initialTranscript: "eins",
            initialConfidence: 90);

        AssertCapturedDigits(result, expectedDigits: "13", expectedConfidence: 85);
    }

    // Der Wiederholungsbefehl fügt keinen Block hinzu. Seine Konfidenz 99 trägt deshalb nicht bei.
    [Fact]
    public async Task ReadbackCommandTurn_DoesNotContributeItsConfidence()
    {
        var run = await RunAsync(
            CapturesUntilSilence(("block wiederholen", 99), ("zwei", 85)),
            initialTranscript: "eins",
            initialConfidence: 90,
            trackRepairs: true);

        AssertCapturedDigits(run.Result, expectedDigits: "12", expectedConfidence: 85);
        VerifyRepairAttempt(run.FormTelemetry, DigitsWorkflowRepairEventCodes.ReadbackDigits, Times.Once());
    }
}
