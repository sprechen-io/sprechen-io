using Moq;
using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSessionFeedbackFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSessionRunnerFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSessionTelemetryFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSessionRunnerTests))]
public sealed class FormVoiceCommandSessionRunnerRestoredTerminalTests
{
    [Fact]
    public async Task RunAsync_WhenRestoredCheckpointIsAlreadyFaulted_ReportsPermanentFailureWithoutStartingDialog()
    {
        var scenario = CreateScenario(
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                startException: new EvaluationTelemetryDeliveryRejectedException(422)));

        var result = await scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        Assert.True(result.WasAbandoned);
        scenario.TerminalSpeech.Verify(
            speech => speech.SpeakSafeAsync(
                FormDialogFlowPromptTextResolver.GetEvaluationPermanentFailurePrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                CancellationToken.None),
            Times.Once);
        VerifySessionWasNotEnded(scenario.Telemetry);
        scenario.SurfaceController.Verify(controller => controller.BeginSession(), Times.Never);
        scenario.Earcon.Verify(
            earcon => earcon.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RunAsync_RestoredAcceptedTerminalSkipsTaskReplayAndPublishesOnlyAfterOriginalReceipt()
    {
        var acceptanceSource = new TaskCompletionSource<EvaluationSessionAcceptance>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var scenario = CreateScenario(evaluation: ForRestoredTerminal(
            acceptanceSource.Task, ParticipantTaskTerminationClassification.Completed));

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        Assert.False(runTask.IsCompleted);
        scenario.TerminalSpeech.Verify(
            speech => speech.SpeakSafeAsync(
                FormDialogFlowPromptTextResolver.GetFormSubmittedPrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                CancellationToken.None),
            Times.Never);

        var acceptance = CreateAcceptance();
        acceptanceSource.SetResult(acceptance);
        var result = await runTask;

        Assert.True(result.WasSubmitted);
        VerifyRestoredTerminalCommit(scenario.Telemetry, scenario.SurfaceController, acceptance);
        scenario.Earcon.Verify(
            earcon => earcon.PlayAsync(EarconId.FlowDone, CancellationToken.None),
            Times.Once);
        scenario.TerminalSpeech.Verify(
            speech => speech.SpeakSafeAsync(
                FormDialogFlowPromptTextResolver.GetFormSubmittedPrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task RunAsync_RestoredAbandonedRunWaitsForCommitAndAsksForAnExplicitRestartWithoutCompletionCue()
    {
        var acceptanceSource = new TaskCompletionSource<EvaluationSessionAcceptance>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var scenario = CreateScenario(evaluation: ForRestoredTerminal(
            acceptanceSource.Task, ParticipantTaskTerminationClassification.SessionAbandoned));

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        Assert.False(runTask.IsCompleted);
        scenario.SurfaceController.Verify(controller => controller.BeginSession(), Times.Never);

        var acceptance = CreateAcceptance();
        acceptanceSource.SetResult(acceptance);
        var result = await runTask;

        Assert.True(result.WasAbandoned);
        VerifyRestoredTerminalCommit(scenario.Telemetry, scenario.SurfaceController, acceptance);
        scenario.Earcon.Verify(
            earcon => earcon.PlayAsync(EarconId.FlowDone, It.IsAny<CancellationToken>()),
            Times.Never);
        scenario.TerminalSpeech.Verify(
            speech => speech.SpeakSafeAsync(
                FormDialogFlowPromptTextResolver.GetEvaluationRestoredAbandonedPrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                CancellationToken.None),
            Times.Once);
    }

    [Theory]
    [InlineData(ParticipantTaskTerminationClassification.ParticipantCancelled)]
    [InlineData(ParticipantTaskTerminationClassification.TechnicalFailure)]
    public async Task RunAsync_RestoredParticipantTerminalSpeaksExactCommittedOutcomeWithoutCompletionCue(
        ParticipantTaskTerminationClassification terminationClassification)
    {
        var acceptanceSource = new TaskCompletionSource<EvaluationSessionAcceptance>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var localCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var commitObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var scenario = CreateScenario(evaluation: ForRestoredTerminal(
            acceptanceSource.Task,
            terminationClassification,
            commitTask: localCommit.Task,
            commitObserver: () => commitObserved.TrySetResult()));

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        Assert.False(runTask.IsCompleted);
        AssertNoTerminalAudio(scenario.TerminalSpeech, scenario.Earcon);

        acceptanceSource.SetResult(CreateAcceptance());
        await commitObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.False(runTask.IsCompleted);
        AssertNoTerminalAudio(scenario.TerminalSpeech, scenario.Earcon);

        localCommit.SetResult();
        var result = await runTask;

        Assert.Equal(
            terminationClassification == ParticipantTaskTerminationClassification.ParticipantCancelled,
            result.WasCancelled);
        Assert.Equal(
            terminationClassification == ParticipantTaskTerminationClassification.TechnicalFailure,
            result.WasAbandoned);
        var speech = Assert.Single(scenario.TerminalSpeech.Invocations);
        var expectedPrompt = terminationClassification == ParticipantTaskTerminationClassification.ParticipantCancelled
            ? FormDialogFlowPromptTextResolver.GetEvaluationTaskCancelledPrompt("de")
            : FormDialogFlowPromptTextResolver.GetEvaluationTechnicalFailurePrompt("de");
        Assert.Equal(expectedPrompt, speech.Arguments[0]);
        Assert.Empty(scenario.Earcon.Invocations);
    }

    [Theory]
    [InlineData(ParticipantTaskTerminationClassification.Completed)]
    [InlineData(ParticipantTaskTerminationClassification.ParticipantCancelled)]
    [InlineData(ParticipantTaskTerminationClassification.TechnicalFailure)]
    [InlineData(ParticipantTaskTerminationClassification.SessionAbandoned)]
    public async Task RunAsync_WhenRestoredTerminalSpeechFails_ReturnsOriginalOutcomeWithoutReplay(
        ParticipantTaskTerminationClassification classification)
    {
        var acceptance = CreateAcceptance();
        var scenario = CreateScenario(evaluation: ForRestoredTerminal(Task.FromResult(acceptance), classification));
        scenario.TerminalSpeech.Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), CancellationToken.None))
            .ThrowsAsync(new SpeechErrorException(SpeechErrorCode.ProviderFailure, "synthetic terminal audio timeout"));

        var result = await scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        Assert.Equal(classification == ParticipantTaskTerminationClassification.Completed, result.WasSubmitted);
        Assert.Equal(classification == ParticipantTaskTerminationClassification.ParticipantCancelled, result.WasCancelled);
        Assert.Equal(classification is ParticipantTaskTerminationClassification.TechnicalFailure or
            ParticipantTaskTerminationClassification.SessionAbandoned, result.WasAbandoned);
        Assert.Equal(scenario.Context.ValuesByVariableId, result.ValuesByVariableId);
        VerifyRestoredTerminalCommit(scenario.Telemetry, scenario.SurfaceController, acceptance);
        Assert.Single(scenario.TerminalSpeech.Invocations);
    }

    private static void VerifyRestoredTerminalCommit(
        Mock<IEvaluationSessionTelemetry> telemetry,
        Mock<ISpeechAssistantFormSurfaceController> surface,
        EvaluationSessionAcceptance acceptance)
    {
        telemetry.Verify(t => t.CommitSessionAsync(acceptance, CancellationToken.None), Times.Once);
        VerifySessionWasNotEnded(telemetry);
        surface.Verify(controller => controller.BeginSession(), Times.Never);
    }
}
