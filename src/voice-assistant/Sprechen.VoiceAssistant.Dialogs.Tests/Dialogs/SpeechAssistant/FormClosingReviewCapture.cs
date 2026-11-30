using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormClosingReviewCapture
{
    private readonly Queue<string?> _transcripts;
    private readonly List<string> _capturePrompts = [];

    public FormClosingReviewCapture(IEnumerable<string?> transcripts)
    {
        _transcripts = new Queue<string?>(transcripts);
        Speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        Speech.SetupValueCapture()
            .ReturnsCapture(
                (prompt, _, _, onStartListening, _, _, _, _) =>
                {
                    _capturePrompts.Add(prompt);
                    CaptureCount++;
                    onStartListening?.Invoke();
                    var transcript = _transcripts.Count > 0 ? _transcripts.Dequeue() : null;
                    if (string.Equals(transcript, "<silence>", StringComparison.Ordinal))
                    {
                        throw new NoSpeechDetectedException();
                    }

                    return Task.FromResult(new SpeechCaptureResult(transcript, null));
                });
        Speech
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    public Mock<IFormVoiceCommandSpeechService> Speech { get; }

    public IReadOnlyList<string> CapturePrompts => _capturePrompts;

    public int CaptureCount { get; private set; }
}
