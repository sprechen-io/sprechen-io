using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Speech.App.Contracts.Evaluation;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.ModelRuntime.Services;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SessionEntryQuestionTestSetup
{
    public static SessionEntryQuestion CreateQuestion(
        ISpeechCaptureClient capture,
        IModeAwareSpeechCaptureClient modeAwareCapture,
        ITextToSpeechPlayer textToSpeech,
        SpeechRecognitionWorker recognition,
        ILogger logger,
        IEvaluationSessionTelemetry telemetry)
    {
        var indicator = new Mock<ISpeechCaptureRecordingIndicator>(MockBehavior.Strict);
        indicator
            .Setup(candidate => candidate.BeginRecordingAsync())
            .ReturnsAsync(Mock.Of<IAsyncDisposable>());

        return new SessionEntryQuestion(
            new SessionEntryLanguageOfferDependencies(
                new UserLanguageState(),
                Mock.Of<IUserLanguageSettingsWorkflow>(),
                textToSpeech,
                indicator.Object,
                capture,
                modeAwareCapture,
                recognition,
                Mock.Of<ISessionEntryCancelVocabulary>(),
                logger,
                telemetry));
    }
}
