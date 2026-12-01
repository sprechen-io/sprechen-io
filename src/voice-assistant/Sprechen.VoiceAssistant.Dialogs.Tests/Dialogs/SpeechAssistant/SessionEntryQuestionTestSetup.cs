using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Speech.App.Contracts.Evaluation;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.ModelRuntime.PromptTemplates;
using Sprechen.Speech.ModelRuntime.Services;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class SessionEntryQuestionTestSetup : IAsyncDisposable
{
    private const string QuestionText = "Welche Sprache?";
    private const string IsoCode = "de";

    private readonly SpeechRecognitionWorker recognition = new(Mock.Of<ISpeechRecognitionClient>());

    internal Mock<ISpeechCaptureClient> Capture { get; } = new(MockBehavior.Strict);
    internal Mock<IModeAwareSpeechCaptureClient> ModeAwareCapture { get; } = new(MockBehavior.Strict);
    internal Mock<ITextToSpeechPlayer> TextToSpeech { get; } = new(MockBehavior.Strict);

    internal void SetUpSilentAnswer(ConcurrentQueue<string> events, Action? onQuestionSpoken = null)
    {
        ModeAwareCapture
            .Setup(client => client.RecordAsync(
                SpeechCaptureMode.ShortConfirmation,
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                events.Enqueue("record");
                return Task.FromException<CapturedSpeechAudio>(new NoSpeechDetectedException());
            });
        TextToSpeech
            .Setup(player => player.SpeakAsync(QuestionText, IsoCode, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                events.Enqueue("speak");
                onQuestionSpoken?.Invoke();
                return Task.CompletedTask;
            });
    }

    internal static IEvaluationSessionTelemetry CreateNoSpeechTelemetry()
    {
        var telemetry = new Mock<IEvaluationSessionTelemetry>(MockBehavior.Strict);
        telemetry.Setup(candidate => candidate.TrackNoSpeechDetected());
        return telemetry.Object;
    }

    internal static ValueTask<SessionEntryAnswer> AskLanguageQuestionAsync(SessionEntryQuestion question)
        => question.AskAsync(
            [new SpokenSegment(QuestionText, IsoCode)],
            IsoCode,
            SessionEntryQuestion.BuildAcceptanceKeyterms(IsoCode),
            TimeSpan.FromSeconds(3),
            CancellationToken.None);

    public ValueTask DisposeAsync() => recognition.DisposeAsync();

    internal SessionEntryQuestion CreateQuestion(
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
                TextToSpeech.Object,
                indicator.Object,
                Capture.Object,
                ModeAwareCapture.Object,
                recognition,
                Mock.Of<ISessionEntryCancelVocabulary>(),
                logger,
                telemetry));
    }
}
