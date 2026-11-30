using Moq;
using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSessionRunnerFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSessionTelemetryFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSessionRunnerTests))]
public sealed class FormVoiceCommandSessionRunnerTerminalAcceptanceTests
{
    [Fact]
    public async Task RunAsync_WhenRuntimeCreationFailsTechnically_AnnouncesOnlyAfterAcceptanceAndCommitWithoutSurface()
    {
        var terminalAcceptance = new TaskCompletionSource<EvaluationSessionAcceptance?>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var localCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completionObserved = new TaskCompletionSource<EvaluationTaskCompletion>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var commitObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var scenario = CreateScenario(
            runtimeCreateException: new InvalidOperationException("runtime failed"),
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                endTask: terminalAcceptance.Task,
                commitTask: localCommit.Task,
                completionObserver: completion => completionObserved.TrySetResult(completion),
                commitObserver: () => commitObserved.TrySetResult()));

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);
        var completion = await completionObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(ParticipantTaskTerminationClassification.TechnicalFailure, completion.TerminationClassification);
        Assert.Empty(scenario.TerminalSpeech.Invocations);
        Assert.Empty(scenario.Earcon.Invocations);
        scenario.SurfaceController.Verify(controller => controller.BeginSession(), Times.Never);

        terminalAcceptance.SetResult(CreateAcceptance());
        await commitObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.False(runTask.IsCompleted);
        Assert.Empty(scenario.TerminalSpeech.Invocations);
        Assert.Empty(scenario.Earcon.Invocations);

        localCommit.SetResult();
        var result = await runTask;

        Assert.True(result.WasAbandoned);
        var speech = Assert.Single(scenario.TerminalSpeech.Invocations);
        Assert.Equal(
            FormDialogFlowPromptTextResolver.GetEvaluationTechnicalFailurePrompt("de"),
            speech.Arguments[0]);
        Assert.Empty(scenario.Earcon.Invocations);
        scenario.SurfaceController.Verify(
            controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            Times.Never);
    }

    [Fact]
    public async Task RunAsync_TerminalResultAndSurfaceWaitForTelemetryTerminalAcceptance()
    {
        var terminalAcceptance = new TaskCompletionSource<EvaluationSessionAcceptance?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var completionObserved = new TaskCompletionSource<EvaluationTaskCompletion>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var scenario = CreateScenario(
            new InvalidOperationException("boom"),
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                endTask: terminalAcceptance.Task,
                completionObserver: completion => completionObserved.TrySetResult(completion)));

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);
        _ = await completionObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.False(runTask.IsCompleted);
        scenario.SurfaceController.Verify(
            controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            Times.Never);

        terminalAcceptance.SetResult(CreateAcceptance());
        var result = await runTask;

        Assert.True(result.WasAbandoned);
        scenario.SurfaceController.Verify(
            controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            Times.Once);
    }

    [Fact]
    public async Task RunAsync_SubmittedTimelineEmitsNoAuditoryOrVisualSuccessBeforeTaskEnd204()
    {
        var terminalAcceptance = new TaskCompletionSource<EvaluationSessionAcceptance?>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var completionObserved = new TaskCompletionSource<EvaluationTaskCompletion>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var scenario = CreateScenario(
            successfulSubmission: true,
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                endTask: terminalAcceptance.Task,
                completionObserver: completion => completionObserved.TrySetResult(completion)));

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);
        var completion = await completionObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(ParticipantTaskTerminationClassification.Completed, completion.TerminationClassification);
        Assert.False(runTask.IsCompleted);
        scenario.TerminalSpeech.Verify(
            speech => speech.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        scenario.Earcon.Verify(
            earcon => earcon.PlayAsync(EarconId.FlowDone, It.IsAny<CancellationToken>()),
            Times.Never);
        scenario.SurfaceController.Verify(
            controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            Times.Never);

        terminalAcceptance.SetResult(CreateAcceptance());
        var result = await runTask;

        Assert.True(result.WasSubmitted);
        scenario.TerminalSpeech.Verify(
            speech => speech.SpeakSafeAsync(
                FormDialogFlowPromptTextResolver.GetFormSubmittedPrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                CancellationToken.None),
            Times.Once);
        scenario.Earcon.Verify(
            earcon => earcon.PlayAsync(EarconId.FlowDone, CancellationToken.None),
            Times.Once);
        scenario.SurfaceController.Verify(
            controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            Times.Once);
    }

    [Fact]
    public async Task RunAsync_ConfirmedCancellationSpeaksOnlyAfterAcceptanceAndLocalCommitWithoutCompletionCue()
    {
        var terminalAcceptance = new TaskCompletionSource<EvaluationSessionAcceptance?>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var localCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completionObserved = new TaskCompletionSource<EvaluationTaskCompletion>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var commitObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var scenario = CreateScenario(
            cancelled: true,
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                endTask: terminalAcceptance.Task,
                commitTask: localCommit.Task,
                completionObserver: completion => completionObserved.TrySetResult(completion),
                commitObserver: () => commitObserved.TrySetResult()));

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);
        var completion = await completionObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(ParticipantTaskTerminationClassification.ParticipantCancelled, completion.TerminationClassification);
        Assert.False(runTask.IsCompleted);
        Assert.Empty(scenario.TerminalSpeech.Invocations);
        Assert.Empty(scenario.Earcon.Invocations);

        terminalAcceptance.SetResult(CreateAcceptance());
        await commitObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.False(runTask.IsCompleted);
        Assert.Empty(scenario.TerminalSpeech.Invocations);
        Assert.Empty(scenario.Earcon.Invocations);

        localCommit.SetResult();
        var result = await runTask;

        Assert.True(result.WasCancelled);
        var speech = Assert.Single(scenario.TerminalSpeech.Invocations);
        Assert.Equal(nameof(IFormVoiceCommandSpeechService.SpeakSafeAsync), speech.Method.Name);
        Assert.Equal(
            FormDialogFlowPromptTextResolver.GetEvaluationTaskCancelledPrompt("de"),
            speech.Arguments[0]);
        Assert.Empty(scenario.Earcon.Invocations);
    }

    [Fact]
    public async Task RunAsync_WhenEvaluationIsSuppressed_ReportsOnlyTheCancellationOutcomeWithoutACommitClaim()
    {
        var scenario = CreateScenario(
            cancelled: true,
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                endTask: Task.FromResult<EvaluationSessionAcceptance?>(null)));

        var result = await scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        Assert.True(result.WasCancelled);
        scenario.Telemetry.Verify(
            telemetry => telemetry.CommitSessionAsync(
                It.IsAny<EvaluationSessionAcceptance>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        var speech = Assert.Single(scenario.TerminalSpeech.Invocations);
        Assert.Equal(
            FormDialogFlowPromptTextResolver.GetEvaluationTaskCancelledPrompt("de"),
            speech.Arguments[0]);
        Assert.DoesNotContain("gespeichert", Assert.IsType<string>(speech.Arguments[0]), StringComparison.OrdinalIgnoreCase);
        Assert.Empty(scenario.Earcon.Invocations);
    }
}
