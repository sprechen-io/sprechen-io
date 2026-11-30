using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class DigitsAccumulationScenario
{
    private static readonly IReadOnlyDictionary<string, string> DigitMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["eins"] = "1",
        ["zwei"] = "2",
        ["drei"] = "3",
        ["vier"] = "4",
        ["fünf"] = "5",
        ["sechs"] = "6",
        ["eins zwei"] = "12",
        ["eins zwei drei"] = "123"
    };

    internal static readonly (string? Transcript, int? Confidence) Silence = (null, null);

    internal static Queue<(string? Transcript, int? Confidence)> Captures(
        params (string? Transcript, int? Confidence)[] steps)
        => new(steps);

    internal static async Task<CharacterAccumulationResult> RunAsync(
        Queue<(string? Transcript, int? Confidence)> captures,
        string initialTranscript,
        int? initialConfidence)
    {
        var (result, _) = await RunAsync(captures, initialTranscript, initialConfidence, trackRepairs: false);
        return result;
    }

    internal static async Task<(
        CharacterAccumulationResult Result,
        Mock<IEvaluationFormTelemetry> FormTelemetry)> RunAsync(
        Queue<(string? Transcript, int? Confidence)> captures,
        string initialTranscript,
        int? initialConfidence,
        bool trackRepairs)
    {
        var formTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose);

        var parser = new Mock<IFormTranscriptParser>(MockBehavior.Loose);
        parser
            .Setup(p => p.ParseDigits(It.IsAny<string?>(), It.IsAny<string>()))
            .Returns((string? _, string transcript) =>
                DigitMap.TryGetValue(transcript.Trim(), out var mapped)
                    ? FormTranscriptParseOutcome.Succeeded(mapped)
                    : FormTranscriptParseOutcome.Failed(FormTranscriptParseFailure.NotRecognized));

        var speech = CharacterWorkflowTestSpeech.Create(captures);

        var service = AccumulationWorkflowServiceTestFactory.CreateDigits(formTelemetry.Object, speech.Object, parser.Object);

        var session = AccumulationListeningTurnTestSetup.CreateSession();
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose).Object;
        var autoHelp = AccumulationListeningTurnTestSetup.CreateAutoHelpTracker();

        var result = await service.CaptureDigitsTranscriptAsync(
            FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
                SpellingWorkflowTestFactory.CreateContext("de"),
                new Mock<IFormDialogRuntime>(MockBehavior.Loose).Object,
                SpellingWorkflowTestFactory.CreateField(),
                session,
                AccumulationListeningTurnTestSetup.CreateListeningStateTracker(telemetry, session),
                autoHelp,
                () => Mock.Of<IFormDialogPrivacyReadbackPolicy>()),
            initialTranscript,
            initialConfidence,
            CancellationToken.None);

        return (result, formTelemetry);
    }
}
