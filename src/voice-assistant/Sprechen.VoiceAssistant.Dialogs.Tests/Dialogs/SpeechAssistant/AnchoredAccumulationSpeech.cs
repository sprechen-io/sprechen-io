using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class AnchoredAccumulationSpeech
{
    private static readonly (string? Transcript, int? Confidence) Silence = (null, null);

    private readonly Queue<(string? Transcript, int? Confidence)> _captures = new();
    private readonly Mock<IFormVoiceCommandSpeechService> _speech = new(MockBehavior.Loose);

    internal IFormVoiceCommandSpeechService Service => _speech.Object;

    internal List<string> Spoken { get; } = [];

    internal int RemainingCaptures => _captures.Count;

    internal void Setup()
    {
        _speech
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, VoiceDialogSettings, CancellationToken>((text, _, _, _) =>
            {
                Spoken.Add(text);
                return Task.CompletedTask;
            });
        _speech.SetupValueCapture()
            .ReturnsCapture(
                (_, _, _, onStartListening, _, _, _, _) =>
                {
                    onStartListening();
                    var (transcript, confidence) = _captures.Dequeue();
                    return transcript is null
                        ? Task.FromException<SpeechCaptureResult>(new NoSpeechDetectedException())
                        : Task.FromResult(new SpeechCaptureResult(transcript, confidence));
                });
        _speech.ForwardSingleAttemptCaptureToValueCapture();
    }

    internal void Enqueue((string? Transcript, int? Confidence)[] captures)
    {
        _captures.Clear();
        foreach (var capture in captures)
        {
            _captures.Enqueue(capture);
        }

        // Zwei simulierte Eingaben ohne Sprache beenden den Ablauf auch ohne Abschlusswort.
        _captures.Enqueue(Silence);
        _captures.Enqueue(Silence);
    }
}
