using Moq;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandSessionTelemetryFixture
{
    internal Mock<IEvaluationSessionTelemetry> Telemetry { get; }

    internal EvaluationSession Session { get; }

    internal FormVoiceCommandSessionTelemetryFixture(
        Task<EvaluationSessionAcceptance?>? endTask = null,
        Task? commitTask = null,
        Action<EvaluationTaskCompletion>? completionObserver = null,
        Action? commitObserver = null,
        EvaluationSessionRestoredTerminal? restoredTerminal = null,
        Exception? startException = null)
    {
        Telemetry = new Mock<IEvaluationSessionTelemetry>();
        Session = new EvaluationSession("session-1", EvaluationChannel.Voice, "app", "current")
        {
            RestoredTerminal = restoredTerminal,
        };
        var startSession = Telemetry
            .Setup(t => t.StartSessionAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<EvaluationChannel>(),
                It.IsAny<CancellationToken>()));
        if (startException is null)
        {
            startSession.ReturnsAsync(Session);
        }
        else
        {
            startSession.ThrowsAsync(startException);
        }
        Telemetry
            .Setup(t => t.EndSessionAsync(
                It.IsAny<EvaluationSession>(),
                It.IsAny<EvaluationOutcome>(),
                It.IsAny<EvaluationTaskCompletion>(),
                It.IsAny<CancellationToken>()))
            .Callback<EvaluationSession, EvaluationOutcome, EvaluationTaskCompletion, CancellationToken>(
                (_, _, completion, _) => completionObserver?.Invoke(completion))
            .Returns(endTask ?? Task.FromResult<EvaluationSessionAcceptance?>(CreateAcceptance()));
        Telemetry
            .Setup(t => t.CommitSessionAsync(
                It.IsAny<EvaluationSessionAcceptance>(),
                It.IsAny<CancellationToken>()))
            .Callback<EvaluationSessionAcceptance, CancellationToken>((_, _) => commitObserver?.Invoke())
            .Returns(commitTask ?? Task.CompletedTask);
    }

    internal static FormVoiceCommandSessionTelemetryFixture ForRestoredTerminal(
        Task<EvaluationSessionAcceptance> acceptance,
        ParticipantTaskTerminationClassification classification,
        Task? commitTask = null,
        Action? commitObserver = null)
        => new(
            restoredTerminal: new EvaluationSessionRestoredTerminal(acceptance, classification),
            commitTask: commitTask,
            commitObserver: commitObserver);

    internal static void VerifySessionWasNotEnded(Mock<IEvaluationSessionTelemetry> telemetry)
        => telemetry.Verify(
            t => t.EndSessionAsync(
                It.IsAny<EvaluationSession>(),
                It.IsAny<EvaluationOutcome>(),
                It.IsAny<EvaluationTaskCompletion>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

    internal static EvaluationSessionAcceptance CreateAcceptance()
        => new("session-1", Guid.NewGuid().ToString("D"), new string('a', 64));
}
