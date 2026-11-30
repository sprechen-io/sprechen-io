using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SetAccumulationStrategyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft, welche Beiträge die aggregierte Konfidenz der Auswahl bestimmen.
/// </summary>
[Collection(SetAccumulationStrategyTestCollection.Name)]
public sealed class SetAccumulationStrategyConfidenceTests
{
    [Fact]
    public async Task PickOne_ThenRePrompt_ThenPickAnother_BothInSet_FinalizesOnDone()
    {
        var run = await RunAsync(Captures(("phone", 88), ("fertig", 95)), initialTranscript: "email", initialConfidence: 90);

        Assert.True(run.Result.HasCapturedTranscript);
        // Die kanonische Darstellung sortiert die gesammelten Werte und trennt sie mit |.
        Assert.Equal("email|phone", run.Result.CapturedTranscript);
        // Nur Beiträge zur Auswahl bestimmen deren minimale Konfidenz.
        Assert.Equal(88, run.Result.AggregatedConfidencePercent);
        // Die Aufforderung zwischen Auswahlschritten nennt übernehmen als Abschlussbefehl.
        Assert.Contains(run.CapturePrompts, prompt => prompt.Contains("übernehmen", StringComparison.OrdinalIgnoreCase));
        // Auch fertig kennzeichnet eine nichtleere Auswahl als ausdrücklich übernommen.
        Assert.True(run.Result.FinalizedByExplicitAccept);
    }

    [Fact]
    public async Task RejectedTurnLowConfidence_DoesNotPoisonTheAggregatedConfidence()
    {
        // Die zurückgewiesene Eingabe trägt keinen Auswahlwert bei und darf deshalb
        // die minimale Konfidenz der Auswahl nicht senken.
        var run = await RunAsync(
            Captures(("xyz", 20), ("fertig", 95)),
            initialTranscript: "email",
            initialConfidence: 90);

        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.Equal(90, run.Result.AggregatedConfidencePercent);
    }

    // Eine zurückgewiesene Anfangseingabe trägt keinen Wert bei und wird
    // bei der Konfidenz der späteren Auswahl nicht berücksichtigt.
    [Fact]
    public async Task RejectedInitialTurn_DoesNotContributeItsConfidence()
    {
        var run = await RunAsync(
            Captures(("email", 90), ("fertig", 95)),
            initialTranscript: "murmur",
            initialConfidence: 30);

        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.Equal(90, run.Result.AggregatedConfidencePercent);
    }

    // Auch ein anfänglicher Wiederholungsbefehl trägt keinen Auswahlwert bei.
    // Die Telemetrieprüfung unterscheidet ihn von einer unbekannten Eingabe.
    [Fact]
    public async Task CommandOnlyInitialTurn_DoesNotContributeItsConfidence()
    {
        var run = await RunAsync(
            Captures(("email", 90), ("fertig", 95)),
            initialTranscript: "wiederholen",
            initialConfidence: 30);

        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.Equal(90, run.Result.AggregatedConfidencePercent);
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                SetWorkflowRepairEventCodes.ReadbackSelection),
            Times.Once);
    }

    // Eine erneut genannte Option ergänzt keinen Wert und senkt daher nicht die Konfidenz.
    [Fact]
    public async Task DuplicateOptionTurn_DoesNotContributeItsConfidence()
    {
        var run = await RunAsync(
            Captures(("email", 30), ("fertig", 95)),
            initialTranscript: "email",
            initialConfidence: 90);

        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.Equal(90, run.Result.AggregatedConfidencePercent);
    }

    // Ein tatsächlich beitragender Anfangswert geht dagegen in die minimale Konfidenz ein.
    [Fact]
    public async Task ContributingInitialTurn_FoldsItsConfidenceLikeAnyContributingTurn()
    {
        var run = await RunAsync(
            Captures(("phone", 88), ("fertig", 95)),
            initialTranscript: "email",
            initialConfidence: 60);

        Assert.Equal("email|phone", run.Result.CapturedTranscript);
        Assert.Equal(60, run.Result.AggregatedConfidencePercent);
    }
}
