using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldConfirmationCaptureFixture
{
    internal static Mock<IFormVoiceCommandSpeechService> CreateSpeechWithAffirmativeConfirmation()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("ja", null));
            });
        // Der Mock erlaubt auch die kurze Bestätigung nach der Wertübernahme.
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return speechService;
    }

    internal static Mock<IFormVoiceCommandSpeechService> CreateSpeechWithoutConfirmation()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NoSpeechDetectedException());
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return speechService;
    }

    internal static Mock<IFormDialogRuntime> CreateCapturedValueInterpreter(string transcript, MockBehavior behavior)
    {
        var interpreter = new Mock<IFormDialogRuntime>(behavior);
        interpreter
            .Setup(i => i.TryApplyTranscriptAsync(transcript))
            .ReturnsAsync(new FormInputResult(ValueCaptured: true, Violations: []));
        interpreter
            .Setup(i => i.GetValuesSnapshotAsync())
            .ReturnsAsync(ImmutableDictionary.CreateRange(
                StringComparer.OrdinalIgnoreCase,
                [new KeyValuePair<string, string>("name", transcript)]));
        interpreter.As<IFormDialogPrivacyReadbackPolicy>()
            .Setup(i => i.IsSpellOutAllowedInConfirmationAsync("name"))
            .ReturnsAsync(true);
        return interpreter;
    }

    internal static void ExpectUnansweredConfirmation(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session,
        string fieldId,
        int confidence)
    {
        telemetry
            .Setup(t => t.TrackFieldAttempt(
                session,
                fieldId,
                InputModes.Voice,
                true,
                It.Is<int?>(value => value == confidence)));
        telemetry
            .Setup(t => t.TrackRepairAttempt(
                session,
                fieldId,
                FormVoiceCommandFieldErrorCodes.UnrecognizedInput));
        // Der Mock erwartet auch einen Reparatureintrag mit NoInput für die ausbleibende Bestätigungsantwort.
        telemetry
            .Setup(t => t.TrackRepairAttempt(
                session,
                fieldId,
                FormVoiceCommandFieldErrorCodes.NoInput));
        telemetry
            .Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
    }
}
