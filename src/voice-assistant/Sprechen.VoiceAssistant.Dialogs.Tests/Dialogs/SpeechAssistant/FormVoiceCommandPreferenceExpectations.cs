using System.Linq.Expressions;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandPreferenceExpectations
{
    internal static void ExpectFeedback(
        this Mock<IFormVoiceCommandSpeechService> speechService,
        string isoCode,
        string expectedText)
    {
        speechService.Setup(service => service.SpeakSafeAsync(
                expectedText, isoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    internal static void ExpectFeedback(
        this Mock<IFormVoiceCommandSpeechService> speechService,
        string isoCode,
        Expression<Func<string, bool>> textMatches)
    {
        speechService.Setup(service => service.SpeakSafeAsync(
                It.Is(textMatches), isoCode, It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    internal static void ExpectConfirmation(
        this Mock<IFormVoiceCommandSpeechService> speechService,
        string isoCode,
        Expression<Func<string, bool>> promptMatches,
        bool answer)
    {
        speechService.Setup(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.Is(promptMatches),
                isoCode,
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(answer);
    }

    internal static void ExpectCrossGroupNavigationError(this Mock<IEvaluationTelemetry> telemetry, string errorCode)
    {
        telemetry.Setup(t => t.TrackNavigationError(
            It.IsAny<EvaluationSession>(), errorCode, ConstraintScopes.CrossGroup));
    }
}
