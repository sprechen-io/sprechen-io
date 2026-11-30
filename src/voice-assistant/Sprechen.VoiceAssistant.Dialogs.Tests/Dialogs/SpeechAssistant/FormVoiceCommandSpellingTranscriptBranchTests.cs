using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Wert und Konfidenz, die der Buchstabierablauf an die folgende Wertverarbeitung übergibt.
/// Nur erhaltene Zeichenbeiträge dürfen zur Gesamtkonfidenz beitragen; fehlende Konfidenz bleibt unbekannt.
/// Der Namensfall verwendet den echten Parser, die übrigen Konfidenzfälle einen Mock.
/// </summary>
public sealed class FormVoiceCommandSpellingTranscriptBranchTests
{
    [Fact]
    public async Task StudyMartaSpelling_ReachesApplyAsSpokenWithoutAnExpectedAnswerTerm()
    {
        var parser = new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());

        var result = await RunBranchAsync(
            "capital mike alpha romeo tango alpha",
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>([(null, null), (null, null)]),
            parserOverride: parser,
            isoCode: "en");

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal("Marta", result.RequiredTranscriptForApply);
        Assert.Equal(95, result.SttConfidencePercent);
    }

    [Theory]
    [InlineData("Quatsch")]               // Verworfener erster Beitrag ohne erkannten Buchstaben.
    [InlineData("letzten Block löschen")] // Reiner Löschbefehl bei leerem Zeichenspeicher.
    public async Task NonContributingInitialTurn_WithConfidence_CarriesUnknownConfidenceToTheApplyGate(string initialTranscript)
    {
        var result = await RunBranchAsync(
            initialTranscript,
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>([("Anton", null), (null, null), (null, null)]));

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal("a", result.RequiredTranscriptForApply);
        Assert.Null(result.SttConfidencePercent);
    }

    private static async Task<FormVoiceCommandFieldOrchestrationResult?> RunBranchAsync(
        string initialTranscript,
        Queue<(string? Transcript, int? Confidence)> followUpCaptures,
        IFormTranscriptParser? parserOverride = null,
        string isoCode = "de")
    {
        var formTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose);

        var transcriptParser = parserOverride;
        if (transcriptParser is null)
        {
            var parser = new Mock<IFormTranscriptParser>(MockBehavior.Loose);
            parser
                .Setup(p => p.ParseSpelling(It.IsAny<string?>(), It.IsAny<string>()))
                .Returns<string?, string>((_, transcript) =>
                    string.Equals(transcript.Trim(), "Anton", StringComparison.OrdinalIgnoreCase)
                        ? FormTranscriptParseOutcome.Succeeded("a")
                        : FormTranscriptParseOutcome.Failed(FormTranscriptParseFailure.NotRecognized));
            transcriptParser = parser.Object;
        }

        var speech = CharacterWorkflowTestSpeech.Create(followUpCaptures);

        var renderer = new Mock<IPhoneticSpellOutRenderer>(MockBehavior.Loose);
        renderer
            .Setup(r => r.Render(It.IsAny<string>(), It.IsAny<string>()))
            .Returns<string, string>((value, _) => $"PHON[{value}]");

        var service = SpellingWorkflowServiceTestFactory.Create(
            formTelemetry.Object,
            speech.Object,
            transcriptParser,
            renderer.Object);
        var branch = new FormVoiceCommandSpellingTranscriptBranch(service);

        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateForCharacterAccumulation(
            isoCode, CreateSpellOutAllowedPrivacy);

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
                IsTextField: true,
                IsLiteralMode: false,
                IsDigitsMode: false,
                ShouldExecuteParsedCommand: false,
                ShouldExecuteParsedCommandInDigitsMode: false,
                IsSpellingMode: true));

        return await branch.TryHandleAsync(
            turnContext,
            interpretation,
            sttConfidencePercent: 95,
            CancellationToken.None);
    }

    private static Mock<IFormDialogPrivacyReadbackPolicy> CreateSpellOutAllowedPrivacy()
    {
        var privacy = new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Loose);
        privacy
            .Setup(p => p.IsSpellOutAllowedInConfirmationAsync(It.IsAny<string>()))
            .ReturnsAsync(true);
        return privacy;
    }
}
