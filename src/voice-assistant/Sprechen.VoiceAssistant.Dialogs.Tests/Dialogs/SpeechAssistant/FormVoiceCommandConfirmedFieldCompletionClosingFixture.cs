using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionFeedbackFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandConfirmedFieldCompletionClosingFixture
{
    internal static FormClosingReviewTurnFlow CreateNoopClosingFlow()
        => new(
            new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose).Object,
            new FormVoiceCommandGlobalCommandExecutionService(
                Mock.Of<IEvaluationCommandTelemetry>(),
                Mock.Of<IFormVoiceCommandGlobalCommandRouter>()));

    internal static (
        FormClosingReviewTurnFlow Flow,
        Mock<IFormVoiceCommandSpeechService> Speech,
        Mock<IFormVoiceCommandGlobalCommandRouter> Router,
        Mock<IEarconPlayer> Earcon) CreateClosingFlow(params string?[] transcripts)
    {
        var queue = new Queue<string?>(transcripts);
        var speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speech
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
                    onStartListening?.Invoke();
                    var transcript = queue.Count > 0 ? queue.Dequeue() : null;
                    if (string.Equals(transcript, "<silence>", StringComparison.Ordinal))
                    {
                        throw new NoSpeechDetectedException();
                    }

                    return Task.FromResult(new SpeechCaptureResult(transcript, null));
                });
        speech
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Loose);
        var earcon = CreateEarconPlayer();
        var flow = new FormClosingReviewTurnFlow(
            speech.Object,
            new FormVoiceCommandGlobalCommandExecutionService(Mock.Of<IEvaluationCommandTelemetry>(), router.Object));
        return (flow, speech, router, earcon);
    }
}
