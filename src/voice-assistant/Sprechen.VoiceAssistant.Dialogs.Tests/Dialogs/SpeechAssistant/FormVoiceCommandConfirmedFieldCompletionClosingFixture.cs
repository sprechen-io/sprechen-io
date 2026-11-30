using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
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
        Mock<IEarconPlayer> Earcon) CreateExplicitSubmitClosingFlow()
    {
        var closing = CreateClosingFlow("absenden");
        closing.Router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value == "submit"),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(VoiceCommandDialogResult.Submitted(
                "app",
                "current",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));

        return closing;
    }

    private static (
        FormClosingReviewTurnFlow Flow,
        Mock<IFormVoiceCommandSpeechService> Speech,
        Mock<IFormVoiceCommandGlobalCommandRouter> Router,
        Mock<IEarconPlayer> Earcon) CreateClosingFlow(params string?[] transcripts)
    {
        var queue = new Queue<string?>(transcripts);
        var speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speech.SetupValueCapture()
            .ReturnsCapture(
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
