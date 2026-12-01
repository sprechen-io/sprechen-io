using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SpellingAccumulationScenario
{
    private static readonly IReadOnlyDictionary<string, string> LetterMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Martha"] = "m",
        ["Anton"] = "a",
        ["Richard"] = "r",
        ["Kaufmann"] = "k",
        ["Ulrich"] = "u",
        ["Samuel"] = "s",
        ["Berta"] = "b",
        ["AntonBerta"] = "ab",
        ["Cesar"] = "c",
        ["Dora"] = "d"
    };

    internal static Task<CharacterAccumulationResult> RunUntilTwoSilencesAsync(
        (string Transcript, int? Confidence) initial,
        params (string? Transcript, int? Confidence)[] followUps)
        => RunAsync(new SpellingCaptureScript(initial, [.. followUps, SpellingCaptureScript.Silence, SpellingCaptureScript.Silence]));

    public static async Task<CharacterAccumulationResult> RunAsync(
        SpellingCaptureScript capture,
        IFormTranscriptParser? parser = null,
        bool spellOutAllowed = true,
        string isoCode = "de",
        IDialogDecisionSink? decisionSink = null)
    {
        var renderer = SpellingWorkflowTestFactory.CreateValueRenderer();

        var evaluationTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose).Object;
        var service = SpellingWorkflowServiceTestFactory.Create(
            evaluationTelemetry,
            capture.CreateSpeechService(),
            parser ?? CreateLetterParserMock().Object,
            renderer.Object,
            decisionSink: decisionSink);

        return await service.CaptureSpellingTranscriptAsync(
            CreateFieldTurnContext(isoCode, spellOutAllowed),
            capture.Initial.Transcript,
            capture.Initial.Confidence,
            CancellationToken.None);
    }

    public static Mock<IFormTranscriptParser> CreateLetterParserMock()
    {
        var parser = new Mock<IFormTranscriptParser>(MockBehavior.Loose);
        parser
            .Setup(p => p.ParseSpelling(It.IsAny<string?>(), It.IsAny<string>()))
            .Returns<string?, string>((_, transcript) => LetterMap.TryGetValue(transcript.Trim(), out var letter)
                ? FormTranscriptParseOutcome.Succeeded(letter)
                : FormTranscriptParseOutcome.Failed(FormTranscriptParseFailure.NotRecognized));

        return parser;
    }

    public static IFormTranscriptParser CreateRealParser()
        => new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());

    private static FormVoiceCommandFieldTurnContext CreateFieldTurnContext(string isoCode, bool spellOutAllowed)
    {
        var privacy = SpellingWorkflowTestFactory.CreateSpellOutPrivacy(spellOutAllowed);
        var session = AccumulationListeningTurnTestSetup.CreateSession();
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose).Object;
        var tracker = AccumulationListeningTurnTestSetup.CreateListeningStateTracker(telemetry, session);
        var autoHelp = AccumulationListeningTurnTestSetup.CreateAutoHelpTracker();

        return new FormVoiceCommandFieldTurnContext(
            SpellingWorkflowTestFactory.CreateContext(isoCode),
            new Mock<IFormDialogRuntime>(MockBehavior.Loose).Object,
            SpellingWorkflowTestFactory.CreateField(),
            session,
            tracker,
            new FormVoiceCommandFieldFeedback(autoHelp, new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            privacy.Object);
    }
}
