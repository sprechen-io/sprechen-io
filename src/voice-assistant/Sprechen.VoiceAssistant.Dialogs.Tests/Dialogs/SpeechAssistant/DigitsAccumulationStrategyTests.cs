using Xunit.Abstractions;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.DigitsAccumulationScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft zusammengesetzte Zifferneingaben, blockweise Korrekturen und deren Konfidenz.
/// Das Aggregat ist das Minimum der gemeldeten Konfidenzen erhaltener Blöcke.
/// Abgelehnte Eingaben, Befehle und vollständig gelöschte oder ersetzte Blöcke tragen nicht bei.
/// Ohne erhaltene gemeldete Konfidenz bleibt das Aggregat unbekannt.
/// Der Parser-Mock übersetzt eine feste Wortliste in Ziffern; echte Spracherkennung wird nicht geprüft.
/// </summary>
[Collection(nameof(DigitsAccumulationStrategyTests))]
public sealed class DigitsAccumulationStrategyTests
{
    private readonly ITestOutputHelper _output;

    public DigitsAccumulationStrategyTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // Der bekannte Sollwert entsteht nur aus den im endgültigen Wert erhaltenen Blöcken.
    [Fact]
    public async Task WholeSequenceConfidence_UsesOnlySurvivingValueContributions()
    {
        var captures = Captures(
            ("zwei", 90),                  // Bleibt als Ziffer 2 erhalten.
            ("drei", 40),                  // Wird im nächsten Schritt gelöscht; Konfidenz 40 entfällt.
            ("letzten block löschen", 10), // Löscht die Ziffer 3; die Befehls-Konfidenz trägt nicht bei.
            ("vier", 95),                  // Bleibt als Ziffer 4 erhalten.
            ("Quatsch", 5),                // Abgelehnte Eingabe ohne Beitrag zu Wert oder Konfidenz.
            ("fünf", null),                // Bleibt als Ziffer 5 ohne gemeldete Konfidenz erhalten.
            ("sechs", 85),                 // Bleibt als Ziffer 6 erhalten.
            Silence,
            Silence);

        var result = await RunAsync(captures, initialTranscript: "eins", initialConfidence: 90);

        Assert.Equal("12456", result.CapturedTranscript);
        // Erhaltene Konfidenzen: 1=90, 2=90, 4=95, 6=85; das Minimum ist 85.
        // Würden abgelehnte Eingaben oder Befehle mitzählen, sänke das Ergebnis fälschlich auf 5.
        Assert.Equal(85, result.AggregatedConfidencePercent);

        // Die folgende Ausgabe leitet nur eine Konfidenzstufe für diesen Testfall ab.
        // Trotz der Ausgabebezeichnungen confirmationRate und confirmationTurns zählt sie keine
        // tatsächlichen Bestätigungen und liefert keinen Sollwert für die Berechnung der Gesamtkonfidenz.
        var level = SttConfidenceGate.Evaluate(
            SpellingWorkflowTestFactory.CreateContext("de"),
            result.AggregatedConfidencePercent);
        var confirmationTurns = level == SttConfidenceLevel.Sufficient ? 0 : 1;
        _output.WriteLine(
            $"confirmationRate corpus=1 confirmationTurns={confirmationTurns} completedDigitsValues=1 aggregate={result.AggregatedConfidencePercent} note=band-pressure-not-skipped-confirmation");
    }

    [Fact]
    public async Task RejectedInitialTurn_DoesNotContributeItsConfidence()
    {
        var result = await RunAsync(
            Captures(("eins", 90), Silence, Silence),
            initialTranscript: "Quatsch",
            initialConfidence: 30);

        Assert.Equal("1", result.CapturedTranscript);
        Assert.Equal(90, result.AggregatedConfidencePercent);
    }

    // Auch die erste Eingabe trägt ihre Konfidenz bei, wenn ihr Block erhalten bleibt.
    [Fact]
    public async Task ContributingInitialTurn_FoldsItsConfidenceLikeAnyContributingTurn()
    {
        var result = await RunAsync(
            Captures(("zwei", 88), Silence, Silence),
            initialTranscript: "eins",
            initialConfidence: 60);

        Assert.Equal("12", result.CapturedTranscript);
        Assert.Equal(60, result.AggregatedConfidencePercent);
    }

    [Fact]
    public async Task RejectedTurn_DoesNotLowerTheAggregate()
    {
        var result = await RunAsync(
            Captures(("Quatsch", 5), ("zwei", 85), Silence, Silence),
            initialTranscript: "eins",
            initialConfidence: 90);

        Assert.Equal("12", result.CapturedTranscript);
        Assert.Equal(85, result.AggregatedConfidencePercent);
    }

    // Eine gemeldete Konfidenz von null Prozent ist ein Wert und darf nicht wie eine fehlende
    // Konfidenz behandelt werden. Die Schwellenprüfung ordnet sie als Insufficient ein.
    [Fact]
    public async Task ContributingTurnAtZeroConfidence_YieldsZero_AndTheGateRejectsByDesign()
    {
        var result = await RunAsync(
            Captures(("zwei", 90), Silence, Silence),
            initialTranscript: "eins",
            initialConfidence: 0);

        Assert.Equal("12", result.CapturedTranscript);
        Assert.Equal(0, result.AggregatedConfidencePercent);
        Assert.Equal(
            SttConfidenceLevel.Insufficient,
            SttConfidenceGate.Evaluate(
                SpellingWorkflowTestFactory.CreateContext("de"),
                result.AggregatedConfidencePercent));
    }

    // Auch bei einer Konfidenz von 100 Prozent bleibt das Minimum der erhaltenen Blöcke maßgeblich.
    [Fact]
    public async Task ContributingTurnAtFullConfidence_FoldsNormally()
    {
        var result = await RunAsync(
            Captures(("zwei", 95), Silence, Silence),
            initialTranscript: "eins",
            initialConfidence: 100);

        Assert.Equal("12", result.CapturedTranscript);
        Assert.Equal(95, result.AggregatedConfidencePercent);
    }

    // Ohne gemeldete Konfidenz eines erhaltenen Blocks bleibt das Aggregat unbekannt.
    // Eine nachgelagerte Bestätigung wird hier nicht geprüft.
    [Fact]
    public async Task OnlyNullConfidences_YieldUnknownAggregateConfidence()
    {
        var result = await RunAsync(
            Captures(("zwei", null), Silence, Silence),
            initialTranscript: "eins",
            initialConfidence: null);

        Assert.Equal("12", result.CapturedTranscript);
        Assert.Null(result.AggregatedConfidencePercent);
    }
}
