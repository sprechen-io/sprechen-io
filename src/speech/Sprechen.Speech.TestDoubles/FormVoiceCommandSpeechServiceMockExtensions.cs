using System.Linq.Expressions;
using Moq;
using Moq.Language;
using Moq.Language.Flow;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.TestDoubles;

public static class FormVoiceCommandSpeechServiceMockExtensions
{
    private static readonly Expression<Func<IFormVoiceCommandSpeechService, Task<SpeechCaptureResult>>> AnyValueCapture =
        s => s.CaptureTranscriptAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<Action>(),
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<RecognitionProfile>(),
            It.IsAny<SpeechKeyterms?>(),
            It.IsAny<CancellationToken>());

    public static ISetup<IFormVoiceCommandSpeechService, Task<SpeechCaptureResult>> SetupValueCapture(
        this Mock<IFormVoiceCommandSpeechService> speechService)
        => speechService.Setup(AnyValueCapture);

    public static void VerifyValueCapture(
        this Mock<IFormVoiceCommandSpeechService> speechService,
        Times times)
        => speechService.Verify(AnyValueCapture, times);

    public static IReturnsResult<IFormVoiceCommandSpeechService> ReturnsCapture(
        this IReturns<IFormVoiceCommandSpeechService, Task<SpeechCaptureResult>> setup,
        Func<
            string,
            string,
            FormVoiceCommandCaptureSettings,
            Action,
            SpeechCaptureTelemetryContext?,
            RecognitionProfile,
            SpeechKeyterms?,
            CancellationToken,
            Task<SpeechCaptureResult>> capture)
        => setup.Returns(capture);

    // Bestätigungen nutzen hier die vorbereiteten Antworten der allgemeinen Aufnahme.
    // Dabei wird das Gesprächsprofil verwendet; Schlüsselbegriffe werden nicht weitergegeben.
    public static Mock<IFormVoiceCommandSpeechService> ForwardConfirmationCaptureToValueCapture(
        this Mock<IFormVoiceCommandSpeechService> speechService)
    {
        ArgumentNullException.ThrowIfNull(speechService);

        speechService
            .Setup(s => s.CaptureConfirmationTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>(
                (prompt, isoCode, captureSettings, onStartListening, telemetryContext, _, cancellationToken) =>
                    speechService.Object.CaptureTranscriptAsync(
                        prompt,
                        isoCode,
                        captureSettings,
                        onStartListening,
                        telemetryContext,
                        RecognitionProfile.Conversational,
                        keyterms: null,
                        cancellationToken));

        return speechService;
    }

    public static Mock<IFormVoiceCommandSpeechService> ForwardSingleAttemptCaptureToValueCapture(
        this Mock<IFormVoiceCommandSpeechService> speechService)
    {
        ArgumentNullException.ThrowIfNull(speechService);

        speechService
            .Setup(s => s.CaptureTranscriptSingleAttemptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsCapture(
                (prompt, isoCode, captureSettings, onStartListening, telemetryContext, recognitionProfile, keyterms, cancellationToken) =>
                    speechService.Object.CaptureTranscriptAsync(
                        prompt,
                        isoCode,
                        captureSettings,
                        onStartListening,
                        telemetryContext,
                        recognitionProfile,
                        keyterms,
                        cancellationToken));

        return speechService;
    }
}
