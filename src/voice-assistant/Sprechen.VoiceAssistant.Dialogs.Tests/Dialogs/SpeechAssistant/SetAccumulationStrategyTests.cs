using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SetAccumulationStrategyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft das Erweitern und Abschließen einer Mehrfachauswahl.
/// </summary>
[Collection(SetAccumulationStrategyTestCollection.Name)]
public sealed class SetAccumulationStrategyTests
{
    [Fact]
    public async Task NamingAnotherOption_AddsToTheSet_InsteadOfReplacing()
    {
        var run = await RunAsync(Captures(("phone", 90), ("sms", 90), ("fertig", 90)), initialTranscript: "email", initialConfidence: 90);

        Assert.Equal("email|phone|sms", run.Result.CapturedTranscript);
    }

    [Fact]
    public async Task NonEmptySilence_AfterRePrompt_AlsoFinalizesTheSet()
    {
        // Zwei simulierte stille Aufnahmen schließen die bereits nichtleere Auswahl ab.
        var run = await RunAsync(Captures(Silence, Silence), initialTranscript: "email", initialConfidence: 90);

        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.Contains(run.Spoken, line => line.Contains("übernehmen", StringComparison.OrdinalIgnoreCase));
        // Ein Abschluss durch Stille setzt keine ausdrückliche Übernahme voraus;
        // die nachfolgende Bestätigung darf deshalb nicht übersprungen werden.
        Assert.False(run.Result.FinalizedByExplicitAccept);
    }

    [Theory]
    [InlineData("fertig")]
    [InlineData("absenden")]
    [InlineData("ich bin fertig")]
    public async Task DonePhrase_RoutedThroughSharedResolver_FinalizesTheSet(string donePhrase)
    {
        // Die gemeinsame Befehlsauswertung akzeptiert auch alternative Abschlussformulierungen.
        var run = await RunAsync(Captures((donePhrase, 99)), initialTranscript: "email", initialConfidence: 90);

        Assert.True(run.Result.HasCapturedTranscript);
        Assert.Equal("email", run.Result.CapturedTranscript);
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(It.IsAny<EvaluationSession>(), It.IsAny<string>(), SetWorkflowRepairEventCodes.UnrecognizedSelection),
            Times.Never);
    }

    [Fact]
    public async Task DoneOnEmpty_SpeaksNoneSelectedYet_NeverRendersEmptySelectedList_AndDoesNotComplete()
    {
        // Bei einer erforderlichen Auswahl wird ein vorzeitiger Abschluss abgewiesen.
        // Der angeforderte Text muss den leeren Zustand benennen, ohne eine leere Liste auszugeben.
        var run = await RunAsync(Captures(("email", 90), ("fertig", 95)), initialTranscript: "fertig", initialConfidence: null);

        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.Contains(run.Spoken, line => line.Contains("Noch nichts gewählt", StringComparison.Ordinal));
        Assert.Contains(run.Spoken, line => line.Contains("E-Mail", StringComparison.Ordinal));
        foreach (var line in run.Spoken.Concat(run.CapturePrompts))
        {
            Assert.DoesNotContain("Gewählt: .", line, StringComparison.Ordinal);
            Assert.DoesNotContain("Gewählt:.", line, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task RepeatedDoneOnEmpty_ClimbsTheAutoHelpLadder_InsteadOfLoopingForever()
    {
        // Wiederholtes Abschließen ohne Auswahl soll die automatische Feldhilfe auslösen.
        var run = await RunAsync(
            Captures(("fertig", 95), ("fertig", 95), ("email", 90), ("fertig", 95)),
            initialTranscript: "fertig",
            initialConfidence: null);

        Assert.Equal("email", run.Result.CapturedTranscript);
        run.HelpPromptService.Verify(
            s => s.SpeakHelpForFocusedFieldAsync(
                It.IsAny<IFormDialogRuntime>(),
                It.IsAny<IFormVoiceCommandDialogStateTracker>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task EmptySetDone_SpeaksNoValueCue_AndTracksRepair_NotSilent()
    {
        // Ein Abschluss ohne erforderliche Auswahl meldet NoValue und lässt eine weitere Eingabe zu.
        var run = await RunAsync(Captures(("email", 90), ("fertig", 95)), initialTranscript: "fertig", initialConfidence: null);

        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.NotEmpty(run.Spoken);
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(It.IsAny<EvaluationSession>(), "contactChannels", SetWorkflowRepairEventCodes.NoValue),
            Times.AtLeastOnce);
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(It.IsAny<EvaluationSession>(), It.IsAny<string>(), SetWorkflowRepairEventCodes.UnrecognizedSelection),
            Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(null)]
    public async Task DoneOnEmpty_OptionalSet_CompletesWithEmptySelection_InsteadOfRefusing(int? minSelected)
    {
        // Ohne Mindestanzahl darf eine leere Auswahl abgeschlossen werden.
        // Dieser Fall benötigt keine weitere Aufnahme.
        var run = await RunAsync(
            Captures(),
            initialTranscript: "fertig",
            initialConfidence: 95,
            minSelected: minSelected);

        Assert.True(run.Result.HasCapturedTranscript);
        // Eine leere Auswahl wird kanonisch als leere Zeichenfolge dargestellt.
        Assert.Equal(string.Empty, run.Result.CapturedTranscript);
        // Auch die leere optionale Auswahl bleibt ohne Kennzeichen für ausdrückliche Übernahme.
        Assert.False(run.Result.FinalizedByExplicitAccept);
        // Der zulässige leere Abschluss darf keine NoValue-Meldung auslösen.
        Assert.DoesNotContain(run.Spoken, line => line.Contains("Noch nichts gewählt", StringComparison.Ordinal));
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(It.IsAny<EvaluationSession>(), It.IsAny<string>(), SetWorkflowRepairEventCodes.NoValue),
            Times.Never);
    }

    [Fact]
    public async Task DoneOnEmpty_RequiredSet_MinimumOne_StillRefusesWithNoneSelectedYet()
    {
        // Bei Mindestanzahl eins bleibt der leere Abschluss unzulässig.
        var run = await RunAsync(
            Captures(("email", 90), ("fertig", 95)),
            initialTranscript: "fertig",
            initialConfidence: 95,
            minSelected: 1);

        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.Contains(run.Spoken, line => line.Contains("Noch nichts gewählt", StringComparison.Ordinal));
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(It.IsAny<EvaluationSession>(), "contactChannels", SetWorkflowRepairEventCodes.NoValue),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task AcceptWord_OnNonEmptySelection_FinalizesWithExplicitAcceptFlag()
    {
        var run = await RunAsync(Captures(("übernehmen", 95)), initialTranscript: "email", initialConfidence: 90);

        Assert.True(run.Result.HasCapturedTranscript);
        Assert.Equal("email", run.Result.CapturedTranscript);
        Assert.True(run.Result.FinalizedByExplicitAccept);
    }

    [Fact]
    public async Task ExtendThenAccept_NameMoreOptionsAtTheConfirmTurn_ThenAccept_AllInSet()
    {
        var run = await RunAsync(
            Captures(("sms", 90), ("übernehmen", 95)),
            initialTranscript: "email",
            initialConfidence: 90);

        Assert.Equal("email|sms", run.Result.CapturedTranscript);
        Assert.True(run.Result.FinalizedByExplicitAccept);
        Assert.Contains(run.CapturePrompts, prompt => prompt.Contains("übernehmen", StringComparison.OrdinalIgnoreCase));
    }
}

[CollectionDefinition(Name)]
public sealed class SetAccumulationStrategyTestCollection
{
    public const string Name = "Set accumulation strategy";
}
