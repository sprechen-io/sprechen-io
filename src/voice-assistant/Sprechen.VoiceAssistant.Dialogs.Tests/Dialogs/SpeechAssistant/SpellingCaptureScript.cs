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
        var speech = CharacterWorkflowTestSpeech.CreateRecording((text, _) => _spoken.Add(text));

        // Die Aufnahme enthält die für diesen Buchstabierschritt bestimmten Erkennungshinweise.
        speech.SetupValueCapture()
            .ReturnsCapture(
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
