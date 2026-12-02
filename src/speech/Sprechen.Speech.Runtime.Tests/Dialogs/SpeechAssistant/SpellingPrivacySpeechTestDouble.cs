using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpellingPrivacySpeechTestDouble
{
    // Dieselben synthetischen NATO-Buchstabierwörter ergeben den Testwert in allen fünf Sprachfällen.
    private const string SpelledSampleTranscript = "sierra echo charlie romeo echo tango";

    // Annahme- und Absendewort je Sprache aus dem Standard-Kommandokatalog.
    private static readonly IReadOnlyDictionary<string, string> AcceptWords = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["de"] = "übernehmen", ["en"] = "accept", ["fr"] = "accepter", ["es"] = "aceptar", ["it"] = "accettare"
    };

    private static readonly IReadOnlyDictionary<string, string> SubmitWords = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["de"] = "absenden", ["en"] = "submit", ["fr"] = "envoyer", ["es"] = "enviar", ["it"] = "invia"
    };

    public static IFormVoiceCommandSpeechService Create(
        string isoCode,
        FeedbackLog feedback,
        bool confirmReadbackOptIn)
    {
        // Die modellierte Eingaberegel erlaubt diesem sensiblen Feld die Aufnahme
        // ohne vorgeschaltete Zustimmung zum Vorlesen.
        // Nach dem Zeichenblock beenden zwei stille Ergebnisse die Sammlung.
        // Annahme- und Absendewort beantworten danach Bestätigung und Abschluss; bei leerer Queue liefert der Mock null.
        var transcripts = new Queue<string?>(
            [SpelledSampleTranscript, null, null, AcceptWords[isoCode], SubmitWords[isoCode]]);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService.ForwardSingleAttemptCaptureToValueCapture();
        speechService.SetReturnsDefault(Task.CompletedTask);
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.Is<FormValueCaptureRequest>(request => request.IsoCode == isoCode),
                It.IsAny<CancellationToken>()))
            .ReturnsCapture(
                (request, _) =>
                {
                    feedback.RecordCapturePrompt(request.Prompt);
                    request.OnStartListening();
                    return Task.FromResult<SpeechCaptureResult>(
                        new SpeechCaptureResult(transcripts.Count > 0 ? transcripts.Dequeue() : null, null));
                });
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), isoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, VoiceDialogSettings, CancellationToken>(RecordSpokenAsync);
        speechService
            .Setup(s => s.SpeakReplayAsync(It.IsAny<string>(), isoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, VoiceDialogSettings, CancellationToken>(RecordSpokenAsync);
        speechService
            .Setup(s => s.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<string>(),
                isoCode,
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .Returns<FormVoiceCommandCaptureSettings, string, string, SpeechCaptureTelemetryContext?, CancellationToken>(
                (_, prompt, _, _, _) =>
                {
                    feedback.RecordConfirmPrompt(prompt);
                    return Task.FromResult<bool?>(confirmReadbackOptIn);
                });

        return speechService.Object;

        Task RecordSpokenAsync(string text, string language, VoiceDialogSettings settings, CancellationToken cancellationToken)
        {
            feedback.RecordSpoken(text);
            return Task.CompletedTask;
        }
    }
}
