using Xunit.Abstractions;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SpellingAccumulationScenario;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SpellingCaptureScript;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Konfidenz der Zeichenblöcke, die im erfassten Wert verbleiben.
/// </summary>
[Collection(nameof(SpellingAccumulationStrategyTests))]
public sealed class SpellingAccumulationConfidenceTests
{
    private readonly ITestOutputHelper _output;

    public SpellingAccumulationConfidenceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // Die minimale Konfidenz berücksichtigt nur erhaltene Zeichenblöcke mit gemeldeter Konfidenz.
    // Zurückgewiesene Eingaben, Befehle und gelöschte Blöcke tragen nicht dazu bei.
    [Fact]
    public async Task WholeSequenceConfidence_UsesOnlySurvivingValueContributions()
    {
        var capture = new SpellingCaptureScript(
            ("Martha", 90),
            ("Anton", 90),                   // bleibt als a erhalten
            ("Richard", 40),                 // wird im folgenden Schritt gelöscht
            ("letzten Block löschen", 10),   // löscht r und trägt keine Wertkonfidenz bei
            ("Kaufmann", 95),                // bleibt als k erhalten
            ("Quatsch", 5),                  // liefert keinen erkannten Zeichenblock
            ("Ulrich", null),                // bleibt als u ohne gemeldete Konfidenz erhalten
            ("Samuel", 85),                  // bleibt als s erhalten
            Silence,
            Silence);

        var result = await RunAsync(capture);

        Assert.Equal("makus", result.CapturedTranscript);
        // Erhaltene Konfidenzen: m=90, a=90, k=95 und s=85; ihr Minimum ist 85.
        Assert.Equal(85, result.AggregatedConfidencePercent);

        // Zusätzliche Diagnose: Die Konfidenz wird anhand der modellierten Schwellen eingeordnet.
        // Der ausgegebene Zähler leitet sich daraus ab; ein tatsächlicher Bestätigungsschritt wird nicht ausgeführt.
        var level = SttConfidenceGate.Evaluate(
            SpellingWorkflowTestFactory.CreateContext("de"),
            result.AggregatedConfidencePercent);
        var confirmationTurns = level == SttConfidenceLevel.Sufficient ? 0 : 1;
        _output.WriteLine(
            $"confirmationRate corpus=1 confirmationTurns={confirmationTurns} completedSpellingValues=1 aggregate={result.AggregatedConfidencePercent}");
    }

    // Mit dem gelöschten Block entfällt auch dessen niedrige Konfidenz.
    [Fact]
    public async Task RemoveLastCharacter_DropsTheDeletedSegmentConfidence()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), ("Berta", 40), ("zurück", 90), Silence, Silence);

        var result = await RunAsync(capture);

        Assert.Equal("a", result.CapturedTranscript);
        Assert.Equal(90, result.AggregatedConfidencePercent);
    }

    // Eine nicht auswertbare Eingabe ergänzt keinen Block und senkt die Wertkonfidenz nicht.
    [Fact]
    public async Task RejectedTurn_DoesNotLowerTheAggregate()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), ("Quatsch", 5), ("Berta", 85), Silence, Silence);

        var result = await RunAsync(capture);

        Assert.Equal("ab", result.CapturedTranscript);
        Assert.Equal(85, result.AggregatedConfidencePercent);
    }

    // Die Konfidenz eines Löschbefehls beschreibt keinen Teil des verbleibenden Werts.
    [Fact]
    public async Task CommandTurn_DoesNotLowerTheAggregate()
    {
        var capture = new SpellingCaptureScript(
            ("Anton", 90),
            ("letzten Block löschen", 10),
            ("Berta", 85),
            Silence,
            Silence);

        var result = await RunAsync(capture);

        Assert.Equal("b", result.CapturedTranscript);
        Assert.Equal(85, result.AggregatedConfidencePercent);
    }

    // Ohne gemeldete Konfidenz eines erhaltenen Blocks bleibt auch das Gesamtergebnis unbekannt.
    [Fact]
    public async Task OnlyNullConfidences_YieldUnknownAggregateConfidence()
    {
        var capture = new SpellingCaptureScript(("Martha", null), ("Anton", null), Silence, Silence);

        var result = await RunAsync(capture);

        Assert.Equal("ma", result.CapturedTranscript);
        Assert.Null(result.AggregatedConfidencePercent);
    }
}
