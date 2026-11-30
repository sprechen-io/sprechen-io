using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandAdditionalFieldProposalFixture
{
    internal static (
        FormInterpreterRuntimeOwner Interpreter,
        Mock<IEvaluationCommandTelemetry> CommandTelemetry,
        FormVoiceCommandAdditionalFieldProposalHandler Handler,
        Mock<IFormVoiceCommandSpeechService> SpeechService,
        List<string> SpokenTexts) CreateScenario(FormContract contract, string? decisionTranscript)
    {
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, speechService, spokenTexts) = CreateHandler(commandTelemetry.Object, decisionTranscript);

        return (interpreter, commandTelemetry, handler, speechService, spokenTexts);
    }

    internal static void VerifyOutcome(
        Mock<IEvaluationCommandTelemetry> commandTelemetry,
        EvaluationSession session,
        string expectedResult)
        => commandTelemetry.Verify(
            t => t.TrackAmbiguityResolved(
                session,
                TelemetryAmbiguityTypes.FieldNameVsContent,
                TelemetryAmbiguityResolutionStrategies.OptInProposal,
                TelemetryAmbiguitySignalClasses.Clear,
                expectedResult,
                "cityField",
                null),
            Times.Once);

    internal static (
        FormVoiceCommandAdditionalFieldProposalHandler Handler,
        Mock<IFormVoiceCommandSpeechService> SpeechService,
        List<string> SpokenTexts) CreateHandler(
        IEvaluationCommandTelemetry commandTelemetry,
        string? decisionTranscript)
        => CreateHandler(commandTelemetry, [decisionTranscript]);

    internal static (
        FormVoiceCommandAdditionalFieldProposalHandler Handler,
        Mock<IFormVoiceCommandSpeechService> SpeechService,
        List<string> SpokenTexts) CreateHandler(
        IEvaluationCommandTelemetry commandTelemetry,
        IReadOnlyList<string?> decisionTranscripts)
    {
        var remaining = new Queue<string?>(decisionTranscripts);
        var spokenTexts = new List<string>();
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>(
                (_, _, _, onStartListening, _, _, _, _) =>
                {
                    onStartListening();
                    var transcript = remaining.Count > 1
                        ? remaining.Dequeue()
                        : remaining.Count == 1
                            ? remaining.Peek()
                            : null;
                    return Task.FromResult(new SpeechCaptureResult(transcript, null));
                });
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, VoiceDialogSettings, CancellationToken>(
                (text, _, _, _) =>
                {
                    spokenTexts.Add(text);
                    return Task.CompletedTask;
                });

        var handler = new FormVoiceCommandAdditionalFieldProposalHandler(
            commandTelemetry,
            new FormVoiceCommandConfirmationTranscriptCapture(speechService.Object),
            new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()),
            speechService.Object);

        return (handler, speechService, spokenTexts);
    }
}
