using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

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

    public static async Task<CharacterAccumulationResult> RunAsync(
        SpellingCaptureScript capture,
        IFormTranscriptParser? parser = null,
        bool spellOutAllowed = true,
        string isoCode = "de",
        IDialogDecisionSink? decisionSink = null)
    {
        var renderer = new Mock<IPhoneticSpellOutRenderer>(MockBehavior.Loose);
        renderer
            .Setup(r => r.Render(It.IsAny<string>(), It.IsAny<string>()))
            .Returns<string, string>((value, _) => $"PHON[{value}]");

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
        var privacy = new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Loose);
        privacy
            .Setup(p => p.IsSpellOutAllowedInConfirmationAsync(It.IsAny<string>()))
            .ReturnsAsync(spellOutAllowed);

        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose).Object;
        var tracker = new FormVoiceCommandStateTracker(telemetry, session);
        tracker.BeginFieldPrompt("main");
        tracker.BeginListening();

        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings(),
            new Mock<IFormVoiceCommandPromptService>(MockBehavior.Loose).Object,
            new Mock<IFormVoiceCommandDialogStateTracker>(MockBehavior.Loose).Object,
            new Mock<IFormDialogRuntime>(MockBehavior.Loose).Object,
            "de");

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
