using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft, dass nur zum Ziffernwert beitragende Eingaben dessen Konfidenz
/// bestimmen. Fehlen dort Konfidenzen, bleibt das Ergebnis unbekannt;
/// ein verworfener Anfangstext oder reiner Befehl darf es nicht ersetzen.
/// Der Ziffernparser ist für diese Prüfung simuliert.
/// </summary>
public sealed class FormVoiceCommandDigitsTranscriptBranchTests
{
    [Theory]
    [InlineData("Quatsch", 95)]
    [InlineData("Quatsch", 30)]
    [InlineData("letzten block löschen", 95)] // Reiner Löschbefehl bei zunächst leerem Puffer.
    public async Task NonContributingInitialTurn_WithConfidence_CarriesUnknownConfidenceToTheApplyGate(
        string initialTranscript,
        int initialConfidence)
    {
        var result = await RunBranchAsync(
            initialTranscript,
            initialConfidence,
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>([("eins zwei drei", null), (null, null), (null, null)]));

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal("123", result.RequiredTranscriptForApply);
        Assert.Null(result.SttConfidencePercent);
    }

    private static async Task<FormVoiceCommandFieldOrchestrationResult?> RunBranchAsync(
        string initialTranscript,
        int? initialConfidence,
        Queue<(string? Transcript, int? Confidence)> followUpCaptures)
    {
        var formTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose);

        var parser = new Mock<IFormTranscriptParser>(MockBehavior.Loose);
        parser
            .Setup(p => p.ParseDigits(It.IsAny<string?>(), It.IsAny<string>()))
            .Returns((string? _, string transcript) =>
                string.Equals(transcript.Trim(), "eins zwei drei", StringComparison.OrdinalIgnoreCase)
                    ? FormTranscriptParseOutcome.Succeeded("123")
                    : FormTranscriptParseOutcome.Failed(FormTranscriptParseFailure.NotRecognized));

        var speech = CharacterWorkflowTestSpeech.Create(followUpCaptures);

        var service = AccumulationWorkflowServiceTestFactory.CreateDigits(formTelemetry.Object, speech.Object, parser.Object);
        var branch = new FormVoiceCommandDigitsTranscriptBranch(service);

        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateForCharacterAccumulation("de");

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
                IsDigitsMode: true,
                ShouldExecuteParsedCommand: false,
                ShouldExecuteParsedCommandInDigitsMode: false));

        return await branch.TryHandleAsync(
            turnContext,
            interpretation,
            initialConfidence,
            CancellationToken.None);
    }
}
