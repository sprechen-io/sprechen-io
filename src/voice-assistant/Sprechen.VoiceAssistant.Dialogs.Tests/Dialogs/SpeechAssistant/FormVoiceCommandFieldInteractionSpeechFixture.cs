using System.Linq.Expressions;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Moq.Language;
using Moq.Language.Flow;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionSpeechFixture
{
    internal static Mock<IFormVoiceCommandSpeechService> CreateStrictSpeechWithConfirmationForwarding()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        return speechService;
    }

    internal static void AllowGermanFeedback(Mock<IFormVoiceCommandSpeechService> speechService)
    {
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    internal static void AllowGermanFeedback(Mock<IFormVoiceCommandSpeechService> speechService, string prompt)
    {
        speechService
            .Setup(s => s.SpeakSafeAsync(prompt, "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    internal static void SetupReadbackConsent(
        Mock<IFormVoiceCommandSpeechService> speechService,
        bool accepted,
        string? prompt = null)
        => speechService
            .Setup(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.Is<string>(spoken => prompt == null || spoken == prompt),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(accepted);

    internal static void SetupQueuedValueCapture(
        Mock<IFormVoiceCommandSpeechService> speechService,
        Queue<string?> transcripts)
        => SetupValueCapture(speechService, () => transcripts.Count > 0 ? transcripts.Dequeue() : "absenden");

    internal static void SetupValueCapture(
        Mock<IFormVoiceCommandSpeechService> speechService,
        string transcript,
        int? confidence = null)
        => CompleteValueCapture(SetupGermanValueCapture(speechService), () => transcript, confidence);

    internal static void SetupValueCapture(
        Mock<IFormVoiceCommandSpeechService> speechService,
        Queue<string?> transcripts,
        Expression<Func<string, bool>> promptMatches)
        => SetupValueCapture(speechService, () => transcripts.Count > 0 ? transcripts.Dequeue() : "absenden", promptMatches);

    internal static ISetup<IFormVoiceCommandSpeechService, Task<SpeechCaptureResult>> SetupGermanValueCapture(
        Mock<IFormVoiceCommandSpeechService> speechService)
        => speechService.Setup(ValueCapture(promptMatches: null));

    internal static ISetup<IFormVoiceCommandSpeechService, Task<SpeechCaptureResult>> SetupGermanCommandCapture(
        Mock<IFormVoiceCommandSpeechService> speechService)
        => speechService.Setup(s => s.CaptureConfirmationTranscriptAsync(
            It.IsAny<string>(),
            "de",
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<Action>(),
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<SpeechKeyterms?>(),
            It.IsAny<CancellationToken>()));

    internal static void SetupCommandCapture(
        Mock<IFormVoiceCommandSpeechService> speechService,
        string transcript,
        int? confidence = null,
        Action<string>? observePrompt = null)
        => SetupGermanCommandCapture(speechService)
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>(
                (prompt, _, _, onStartListening, _, _, _) =>
                {
                    observePrompt?.Invoke(prompt);
                    onStartListening();
                    return Task.FromResult(new SpeechCaptureResult(transcript, confidence));
                });

    internal static Mock<IFormVoiceCommandSpeechService> CreateOrderedEntrySpeech(
        string groupIntro,
        string? voiceSummary = null,
        Expression<Func<string, bool>>? promptMatches = null)
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var sequence = new MockSequence();
        SetupOrderedAnnouncement(speechService.InSequence(sequence), groupIntro);
        if (voiceSummary is not null)
        {
            SetupOrderedAnnouncement(speechService.InSequence(sequence), voiceSummary);
        }

        var capture = speechService.InSequence(sequence).Setup(ValueCapture(promptMatches));
        CompleteValueCapture(capture, () => "okay weiter");
        return speechService;
    }

    private static void SetupOrderedAnnouncement(
        ISetupConditionResult<IFormVoiceCommandSpeechService> speech,
        string prompt)
    {
        speech.Setup(s => s.SpeakSafeAsync(
                prompt,
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private static void SetupValueCapture(
        Mock<IFormVoiceCommandSpeechService> speechService,
        Func<string?> getTranscript,
        Expression<Func<string, bool>>? promptMatches = null)
        => CompleteValueCapture(speechService.Setup(ValueCapture(promptMatches)), getTranscript);

    private static Expression<Func<IFormVoiceCommandSpeechService, Task<SpeechCaptureResult>>> ValueCapture(
        Expression<Func<string, bool>>? promptMatches)
        => promptMatches is null
            ? s => s.CaptureTranscriptAsync(
                It.IsAny<string>(), "de", It.IsAny<FormVoiceCommandCaptureSettings>(), It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(), It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(), It.IsAny<CancellationToken>())
            : s => s.CaptureTranscriptAsync(
                It.Is(promptMatches), "de", It.IsAny<FormVoiceCommandCaptureSettings>(), It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(), It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(), It.IsAny<CancellationToken>());

    private static void CompleteValueCapture(
        ISetup<IFormVoiceCommandSpeechService, Task<SpeechCaptureResult>> capture,
        Func<string?> getTranscript,
        int? confidence = null)
    {
        capture.ReturnsCapture(
            (_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult(new SpeechCaptureResult(getTranscript(), confidence));
            });
    }
}
