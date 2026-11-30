namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Weitergabe der Konfidenz vom schrittweise erfassten Datum.
/// Ein nicht als vollständiges Datum verwendeter Anfangstext darf die
/// Konfidenz der später erfassten Bestandteile nicht ersetzen. Wird bereits
/// der Anfangstext als vollständiges Datum übernommen, zählt dessen Konfidenz.
/// </summary>
public sealed class FormVoiceCommandDateComponentTranscriptBranchTests
{
    [Theory]
    [InlineData("murmur", 95)]
    [InlineData("murmur", 30)]
    [InlineData("8", 95)]      // Auch eine einzelne Ziffer wird nicht als erster Datumsbestandteil übernommen.
    public async Task NonEscapeInitialTurn_WithConfidence_CarriesUnknownConfidenceToTheApplyGate(
        string initialTranscript,
        int initialConfidence)
    {
        var result = await RunBranchAsync(
            initialTranscript,
            initialConfidence,
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>([("8", null), ("1", null), ("1980", null)]));

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal("1980-01-08", result.RequiredTranscriptForApply);
        Assert.Null(result.SttConfidencePercent);
    }

    [Fact]
    public async Task EscapeInitialTurn_ContributesItsOwnConfidence()
    {
        var result = await RunBranchAsync(
            "achter januar neunzehnhundertachtzig",
            initialConfidence: 62,
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>());

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal("1980-01-08", result.RequiredTranscriptForApply);
        Assert.Equal(62, result.SttConfidencePercent);
    }

    private static async Task<FormVoiceCommandFieldOrchestrationResult?> RunBranchAsync(
        string initialTranscript,
        int? initialConfidence,
        Queue<(string? Transcript, int? Confidence)> followUpCaptures)
    {
        var driver = DateComponentEntryWorkflowTestFixture.CreateDriver((_, onStartListening) =>
        {
            onStartListening();
            return followUpCaptures.Dequeue();
        });
        var branch = new FormVoiceCommandDateComponentTranscriptBranch(driver);

        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateForDateComponents();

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
