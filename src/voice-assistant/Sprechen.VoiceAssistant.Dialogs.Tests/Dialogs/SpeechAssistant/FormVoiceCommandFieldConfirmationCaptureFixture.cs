using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldConfirmationCaptureFixture
{
    internal static Mock<IFormVoiceCommandSpeechService> CreateLooseSpeechWithConfirmationAndFeedback()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return speechService;
    }

    internal static Mock<IFormVoiceCommandSpeechService> CreateSpeechWithAffirmativeConfirmation()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        SetupValueCapture(speechService, "ja");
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
        SetupGermanValueCapture(speechService).ThrowsAsync(new NoSpeechDetectedException());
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
