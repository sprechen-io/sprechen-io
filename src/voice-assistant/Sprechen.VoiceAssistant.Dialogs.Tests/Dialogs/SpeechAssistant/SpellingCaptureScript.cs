using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class SpellingCaptureScript(
    (string Transcript, int? Confidence) initial,
    params (string? Transcript, int? Confidence)[] followUps)
{
    public static readonly (string? Transcript, int? Confidence) Silence = (null, null);
    public static readonly (string? Transcript, int? Confidence) RecognizerFault = ("__fault__", null);

    private readonly Queue<(string? Transcript, int? Confidence)> _followUps = new(followUps);
    private readonly List<string> _spoken = [];
    private readonly List<SpeechCapturePromptPresentation> _presentations = [];

    public (string Transcript, int? Confidence) Initial { get; } = initial;
    public IReadOnlyList<string> Spoken => _spoken;
    public IReadOnlyList<SpeechCapturePromptPresentation> Presentations => _presentations;

    public IFormVoiceCommandSpeechService CreateSpeechService()
    {
        var speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speech
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, VoiceDialogSettings, CancellationToken>((text, _, _, _) =>
            {
                _spoken.Add(text);
                return Task.CompletedTask;
            });

        // Die Aufnahme enthält die für diesen Buchstabierschritt bestimmten Erkennungshinweise.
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
                (_, _, settings, onStartListening, _, _, _, _) => CaptureNext(settings, onStartListening));

        speech.ForwardSingleAttemptCaptureToValueCapture();
        return speech.Object;
    }

    private Task<SpeechCaptureResult> CaptureNext(FormVoiceCommandCaptureSettings settings, Action onStartListening)
    {
        _presentations.Add(settings.PromptPresentation);
        onStartListening();
        var (transcript, confidence) = _followUps.Dequeue();
        if (transcript == RecognizerFault.Transcript)
        {
            return Task.FromException<SpeechCaptureResult>(new SpeechCaptureStreamStalledException());
        }

        return transcript is null
            ? Task.FromException<SpeechCaptureResult>(new NoSpeechDetectedException())
            : Task.FromResult(new SpeechCaptureResult(transcript, confidence));
    }
}
