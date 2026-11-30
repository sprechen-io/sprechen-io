using Moq;
using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSessionRunnerFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSessionRunnerTests))]
public sealed class FormVoiceCommandSessionRunnerTests
{
    [Theory]
    [InlineData("app", "current", "1")]
    [InlineData("other-app", "requested-form", "2")]
    [InlineData("other-app", null, "3")]
    public async Task RunAsync_BindsTelemetryToLoadedFormIndependentlyOfRequestAndVersion(
        string applicationId, string? requestedFormId, string contractVersion)
    {
        var scenario = CreateScenario();
        scenario.Context.Contract.ContractVersion = contractVersion;
        var context = scenario.Context with
        {
            SessionIdentity = scenario.Context.SessionIdentity with
            {
                ApplicationId = applicationId,
                FormId = requestedFormId,
            },
        };

        await scenario.Runner.RunAsync(context, CancellationToken.None);

        scenario.Telemetry.Verify(
            telemetry => telemetry.StartSessionAsync(
                applicationId, "current", "de", EvaluationChannel.Voice, CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task RunAsync_UninitializedLoadedFormIdCannotStartTelemetry()
    {
        var scenario = CreateScenario();
        scenario.Context.Contract.FormId = default;
        Assert.NotEmpty(scenario.Context.Contract.Fields);
        Assert.NotEmpty(scenario.Context.Contract.FieldGroups);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => scenario.Runner.RunAsync(scenario.Context, CancellationToken.None));

        scenario.Telemetry.Verify(
            telemetry => telemetry.StartSessionAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<EvaluationChannel>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RunAsync_WhenFieldWorkPausedMidDialog_ReturnsPausedResultWithHarvestedValues()
    {
        var scenario = CreateScenario();

        var result = await scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        Assert.True(result.WasPaused);
        Assert.Equal("app", result.ApplicationId);
        Assert.Equal("current", result.FormId);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);
    }

    [Fact]
    public async Task RunAsync_WhenFieldWorkPausedMidDialog_StillEndsTelemetrySessionInFinally()
    {
        var scenario = CreateScenario();

        await scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        scenario.Telemetry.Verify(
            t => t.EndSessionAsync(
                scenario.Session,
                It.IsAny<EvaluationOutcome>(),
                It.IsAny<EvaluationTaskCompletion>(),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task RunAsync_WhenRuntimeCreateRejectsInvalidPolicy_EndsSessionWithoutSpokenFailureOrPublication()
    {
        var scenario = CreateScenario(
            promptException: null,
            runtimeCreateException: new FormContractPolicyInvalidException(
                EffectiveSensitiveDataPolicyFailure.UnknownPrivacyClass));

        var thrown = await Assert.ThrowsAsync<FormContractPolicyInvalidException>(
            () => scenario.Runner.RunAsync(scenario.Context, CancellationToken.None));

        Assert.Equal(EffectiveSensitiveDataPolicyFailure.UnknownPrivacyClass, thrown.Failure);
        scenario.Telemetry.Verify(
            t => t.EndSessionAsync(
                scenario.Session,
                It.IsAny<EvaluationOutcome>(),
                It.IsAny<EvaluationTaskCompletion>(),
                CancellationToken.None),
            Times.Once);
        scenario.SpeechCaptureFeedback.Verify(
            feedback => feedback.ReportFailureAsync(
                It.IsAny<SpeechErrorCode>(),
                It.IsAny<string>()),
            Times.Never);
        scenario.SurfaceController.Verify(
            controller => controller.BeginSession(),
            Times.Never);
        scenario.SurfaceController.Verify(
            controller => controller.TryPublishActive(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            Times.Never);
        scenario.SurfaceController.Verify(
            controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            Times.Never);
    }

    [Fact]
    public async Task RunAsync_WhenFieldWorkFailsMidDialog_ReturnsAbandonedResultWithHarvestedValues()
    {
        var scenario = CreateScenario(new InvalidOperationException("boom"));

        var result = await scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        Assert.True(result.WasAbandoned);
        Assert.Equal("app", result.ApplicationId);
        Assert.Equal("current", result.FormId);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);
        scenario.SpeechCaptureFeedback.Verify(
            feedback => feedback.ReportFailureAsync(
                SpeechErrorCode.VoiceCommandDialogFailed,
                "Voice command dialog failed."),
            Times.Never);
        scenario.TerminalSpeech.Verify(
            speech => speech.SpeakSafeAsync(
                FormDialogFlowPromptTextResolver.GetEvaluationTechnicalFailurePrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task RunAsync_WhenUnknownTechnicalFaultEscapesFieldWork_RecordsTechnicalFailure()
    {
        var completionObserved = new TaskCompletionSource<EvaluationTaskCompletion>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var scenario = CreateScenario(
            new InvalidOperationException("boom"),
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                completionObserver: completion => completionObserved.TrySetResult(completion)));

        var result = await scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);
        var completion = await completionObserved.Task;

        Assert.True(result.WasAbandoned);
        Assert.Equal(ParticipantTaskTerminationClassification.TechnicalFailure, completion.TerminationClassification);
        var speech = Assert.Single(scenario.TerminalSpeech.Invocations);
        Assert.Equal(
            FormDialogFlowPromptTextResolver.GetEvaluationTechnicalFailurePrompt("de"),
            speech.Arguments[0]);
        Assert.Empty(scenario.Earcon.Invocations);
    }
}
