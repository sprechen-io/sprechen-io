using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Übergabe einer leeren optionalen Mehrfachauswahl und eines ausgewählten Codes an die nachfolgende Wertverarbeitung.
/// Die Konfidenz stammt nur aus Beiträgen zur fertigen Auswahl.
/// </summary>
public sealed class FormVoiceCommandSetTranscriptBranchTests
{
    private static readonly ImmutableArray<FormChoiceOption> ContactOptions =
    [
        new FormChoiceOption("email", "E-Mail"),
        new FormChoiceOption("phone", "Telefon"),
    ];

    [Fact]
    public async Task OptionalSet_DoneOnEmpty_ContinuesIntoApplyWithTheCanonicalEmptySet()
    {
        // Bei Mindestanzahl null darf „fertig“ ohne Auswahl eine kanonische leere Menge zurückgeben.
        var result = await RunBranchAsync(
            minSelected: 0,
            initialTranscript: "fertig",
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>());

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal(string.Empty, result.RequiredTranscriptForApply);
    }

    [Fact]
    public async Task RequiredSet_DoneOnEmpty_RefusesAndOnlyContinuesAfterASelection()
    {
        // Bei Mindestanzahl eins endet das Sammeln erst nach Auswahl einer Option.
        var result = await RunBranchAsync(
            minSelected: 1,
            initialTranscript: "fertig",
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>([("email", 90), ("fertig", 95)]));

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal("email", result.RequiredTranscriptForApply);
    }

    // Ein verworfener Beitrag oder reiner Befehl darf keine Konfidenz für den späteren Feldwert liefern.
    // Fehlt den eigentlichen Auswahlbeiträgen die Konfidenz, bleibt das Gesamtergebnis unbekannt.
    [Theory]
    [InlineData("murmur")]      // Verworfener erster Beitrag ohne erkannte Option.
    [InlineData("wiederholen")] // Erster Beitrag ist nur ein Wiederholungsbefehl.
    public async Task NonContributingInitialTurn_WithConfidence_CarriesUnknownConfidenceToTheApplyGate(string initialTranscript)
    {
        var result = await RunBranchAsync(
            minSelected: 1,
            initialTranscript: initialTranscript,
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>([("email", null), ("fertig", null)]));

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal("email", result.RequiredTranscriptForApply);
        Assert.Null(result.SttConfidencePercent);
    }

    private static async Task<FormVoiceCommandFieldOrchestrationResult?> RunBranchAsync(
        int? minSelected,
        string initialTranscript,
        Queue<(string? Transcript, int? Confidence)> followUpCaptures)
    {
        var formTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose);

        var parser = SetTranscriptCaptureTestSetup.CreateChoiceParser(ContactOptions);
        var speech = SetTranscriptCaptureTestSetup.CreateSpeech((_, onStartListening, _) =>
        {
            onStartListening();
            var (transcript, confidence) = followUpCaptures.Dequeue();
            return transcript is null
                ? Task.FromException<SpeechCaptureResult>(new NoSpeechDetectedException())
                : Task.FromResult(new SpeechCaptureResult(transcript, confidence));
        });

        var branch = new FormVoiceCommandSetTranscriptBranch(
            AccumulationWorkflowServiceTestFactory.CreateSet(formTelemetry.Object, speech.Object, parser));

        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose).Object;
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Loose).Object;
        var turnContext = new FormVoiceCommandFieldTurnContext(
            SpellingWorkflowTestFactory.CreateContext("de"),
            interpreter,
            SetTranscriptCaptureTestSetup.CreateSetField(minSelected, ContactOptions),
            session,
            ArmInterpretedFieldLoop(new FormVoiceCommandStateTracker(telemetry, session)),
            new FormVoiceCommandFieldFeedback(
                new FormVoiceCommandAutoHelpTracker(
                    new VoiceDialogSettings(),
                    new Mock<IFormVoiceCommandPromptService>(MockBehavior.Loose).Object,
                    new Mock<IFormVoiceCommandDialogStateTracker>(MockBehavior.Loose).Object,
                    interpreter,
                    "de"),
                new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Loose).Object);

        var interpretation = new FormVoiceCommandTranscriptInterpretation(
            new FormVoiceCommandTranscriptSource(
                TrimmedTranscript: initialTranscript,
                InputTranscript: initialTranscript,
                HasExplicitCommandPrefix: false),
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: false,
                ParsedCommandId: string.Empty,
                ParsedCommandArgument: null,
                CommandSignalClass: string.Empty),
            new FormVoiceCommandInterpretationMode(
                IsTextField: false,
                IsLiteralMode: false,
                IsDigitsMode: false,
                ShouldExecuteParsedCommand: false,
                ShouldExecuteParsedCommandInDigitsMode: false));

        return await branch.TryHandleAsync(
            turnContext,
            interpretation,
            sttConfidencePercent: 95,
            CancellationToken.None);
    }

    private static FormVoiceCommandStateTracker ArmInterpretedFieldLoop(FormVoiceCommandStateTracker tracker)
    {
        tracker.BeginFieldPrompt("main");
        tracker.BeginListening();
        tracker.BeginInterpretation();
        return tracker;
    }
}
