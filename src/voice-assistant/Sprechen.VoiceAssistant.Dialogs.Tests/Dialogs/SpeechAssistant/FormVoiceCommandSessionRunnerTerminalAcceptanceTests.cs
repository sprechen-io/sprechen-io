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
        var terminalAcceptance = new PendingTerminalAcceptance();
        var localCommit = new PendingLocalCommit();
        var scenario = CreateScenario(
            runtimeCreateException: new InvalidOperationException("runtime failed"),
            evaluation: terminalAcceptance.CreateTelemetryFixture(localCommit));

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);
        var completion = await terminalAcceptance.WaitForCompletionAsync();

        Assert.Equal(ParticipantTaskTerminationClassification.TechnicalFailure, completion.TerminationClassification);
        AssertNoTerminalAudio(scenario.TerminalSpeech, scenario.Earcon);
        scenario.SurfaceController.Verify(controller => controller.BeginSession(), Times.Never);

        terminalAcceptance.Accept();
        await localCommit.WaitUntilObservedAsync();

        Assert.False(runTask.IsCompleted);
        AssertNoTerminalAudio(scenario.TerminalSpeech, scenario.Earcon);

        localCommit.Complete();
        var result = await runTask;

        Assert.True(result.WasAbandoned);
        var speech = Assert.Single(scenario.TerminalSpeech.Invocations);
        Assert.Equal(
            FormDialogFlowPromptTextResolver.GetEvaluationTechnicalFailurePrompt("de"),
            speech.Arguments[0]);
        Assert.Empty(scenario.Earcon.Invocations);
        VerifyTerminalPublication(scenario.SurfaceController, Times.Never());
    }

    [Fact]
    public async Task RunAsync_TerminalResultAndSurfaceWaitForTelemetryTerminalAcceptance()
    {
        var terminalAcceptance = new PendingTerminalAcceptance();
        var scenario = CreateScenario(
            new InvalidOperationException("boom"),
            evaluation: terminalAcceptance.CreateTelemetryFixture());

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);
        _ = await terminalAcceptance.WaitForCompletionAsync();

        Assert.False(runTask.IsCompleted);
        VerifyTerminalPublication(scenario.SurfaceController, Times.Never());

        terminalAcceptance.Accept();
        var result = await runTask;

        Assert.True(result.WasAbandoned);
        VerifyTerminalPublication(scenario.SurfaceController, Times.Once());
    }

    [Fact]
    public async Task RunAsync_SubmittedTimelineEmitsNoAuditoryOrVisualSuccessBeforeTaskEnd204()
    {
        var terminalAcceptance = new PendingTerminalAcceptance();
        var scenario = CreateScenario(
            successfulSubmission: true,
            evaluation: terminalAcceptance.CreateTelemetryFixture());

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);
        var completion = await terminalAcceptance.WaitForCompletionAsync();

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
        VerifyTerminalPublication(scenario.SurfaceController, Times.Never());

        terminalAcceptance.Accept();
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
        VerifyTerminalPublication(scenario.SurfaceController, Times.Once());
    }

    [Fact]
    public async Task RunAsync_ConfirmedCancellationSpeaksOnlyAfterAcceptanceAndLocalCommitWithoutCompletionCue()
    {
        var terminalAcceptance = new PendingTerminalAcceptance();
        var localCommit = new PendingLocalCommit();
        var scenario = CreateScenario(
            cancelled: true,
            evaluation: terminalAcceptance.CreateTelemetryFixture(localCommit));

        var runTask = scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);
        var completion = await terminalAcceptance.WaitForCompletionAsync();

        Assert.Equal(ParticipantTaskTerminationClassification.ParticipantCancelled, completion.TerminationClassification);
        Assert.False(runTask.IsCompleted);
        AssertNoTerminalAudio(scenario.TerminalSpeech, scenario.Earcon);

        terminalAcceptance.Accept();
        await localCommit.WaitUntilObservedAsync();

        Assert.False(runTask.IsCompleted);
        AssertNoTerminalAudio(scenario.TerminalSpeech, scenario.Earcon);

        localCommit.Complete();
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

    private static void AssertNoTerminalAudio(
        Mock<IFormVoiceCommandSpeechService> speech,
        Mock<IEarconPlayer> earcon)
    {
        Assert.Empty(speech.Invocations);
        Assert.Empty(earcon.Invocations);
    }

    private static void VerifyTerminalPublication(Mock<ISpeechAssistantFormSurfaceController> surface, Times times)
        => surface.Verify(
            controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            times);

    private sealed class PendingTerminalAcceptance
    {
        private readonly TaskCompletionSource<EvaluationSessionAcceptance?> acceptance =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<EvaluationTaskCompletion> completionObserved =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal FormVoiceCommandSessionTelemetryFixture CreateTelemetryFixture(PendingLocalCommit? localCommit = null)
            => new(
                endTask: acceptance.Task,
                commitTask: localCommit?.Task,
                completionObserver: completion => completionObserved.TrySetResult(completion),
                commitObserver: localCommit is null ? null : localCommit.Observe);

        internal Task<EvaluationTaskCompletion> WaitForCompletionAsync()
            => completionObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));

        internal void Accept() => acceptance.SetResult(CreateAcceptance());
    }

    private sealed class PendingLocalCommit
    {
        private readonly TaskCompletionSource commit = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource commitObserved = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal Task Task => commit.Task;

        internal void Observe() => commitObserved.TrySetResult();

        internal Task WaitUntilObservedAsync() => commitObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));

        internal void Complete() => commit.SetResult();
    }
}
