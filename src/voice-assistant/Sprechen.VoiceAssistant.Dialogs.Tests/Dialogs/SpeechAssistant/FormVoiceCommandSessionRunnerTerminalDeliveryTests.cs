using Moq;
using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSessionRunnerFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSessionRunnerTests))]
public sealed class FormVoiceCommandSessionRunnerTerminalDeliveryTests
{
    [Fact]
    public async Task RunAsync_WhenTelemetryDeliveryFailsBeforeAcceptance_DoesNotPublishTerminal()
    {
        var scenario = CreateScenario(
            new InvalidOperationException("boom"),
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                endTask: Task.FromException<EvaluationSessionAcceptance?>(new IOException("delivery failed"))));

        await Assert.ThrowsAsync<IOException>(
            () => scenario.Runner.RunAsync(scenario.Context, CancellationToken.None));

        scenario.SurfaceController.Verify(
            controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            Times.Never);
    }

    [Fact]
    public async Task RunAsync_WhenTerminalDeliveryIsPermanentlyRejected_AnnouncesActionableFailure()
    {
        var scenario = CreateScenario(
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                endTask: Task.FromException<EvaluationSessionAcceptance?>(
                    new EvaluationTelemetryDeliveryRejectedException(422))));

        await Assert.ThrowsAsync<EvaluationTelemetryDeliveryRejectedException>(
            () => scenario.Runner.RunAsync(scenario.Context, CancellationToken.None));

        scenario.TerminalSpeech.Verify(
            speech => speech.SpeakSafeAsync(
                FormDialogFlowPromptTextResolver.GetEvaluationPermanentFailurePrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                CancellationToken.None),
            Times.Once);
        scenario.SurfaceController.Verify(
            controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()),
            Times.Never);
    }

    [Theory]
    [InlineData(ParticipantTaskTerminationClassification.Completed)]
    [InlineData(ParticipantTaskTerminationClassification.ParticipantCancelled)]
    [InlineData(ParticipantTaskTerminationClassification.TechnicalFailure)]
    public async Task RunAsync_WhenOptionalTerminalSpeechFails_PreservesAcceptedOutcomeAndPublication(
        ParticipantTaskTerminationClassification classification)
    {
        EvaluationTaskCompletion? completion = null;
        var committed = false;
        bool? committedWhenSpeechStarted = null;
        var scenario = CreateScenario(
            promptException: new SpeechErrorException(SpeechErrorCode.ProviderFailure, "synthetic first audio timeout"),
            successfulSubmission: classification == ParticipantTaskTerminationClassification.Completed,
            cancelled: classification == ParticipantTaskTerminationClassification.ParticipantCancelled,
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                completionObserver: value => completion = value,
                commitObserver: () => committed = true));
        scenario.TerminalSpeech.Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), CancellationToken.None))
            .Callback(() => committedWhenSpeechStarted = committed)
            .ThrowsAsync(new SpeechErrorException(SpeechErrorCode.ProviderFailure, "synthetic terminal audio timeout"));

        var result = await scenario.Runner.RunAsync(scenario.Context, CancellationToken.None);

        Assert.True(committedWhenSpeechStarted);
        Assert.NotNull(completion);
        Assert.Equal(classification, completion.TerminationClassification);
        Assert.Equal(classification == ParticipantTaskTerminationClassification.Completed, result.WasSubmitted);
        Assert.Equal(classification == ParticipantTaskTerminationClassification.ParticipantCancelled, result.WasCancelled);
        Assert.Equal(classification == ParticipantTaskTerminationClassification.TechnicalFailure, result.WasAbandoned);
        if (classification != ParticipantTaskTerminationClassification.ParticipantCancelled)
            Assert.Equal("Max", result.ValuesByVariableId["name"]);
        scenario.Telemetry.Verify(t => t.EndSessionAsync(scenario.Session, It.IsAny<EvaluationOutcome>(),
            It.IsAny<EvaluationTaskCompletion>(), CancellationToken.None), Times.Once);
        scenario.Telemetry.Verify(t => t.CommitSessionAsync(It.IsAny<EvaluationSessionAcceptance>(), CancellationToken.None), Times.Once);
        scenario.SurfaceController.Verify(c => c.TryPublishTerminal(It.IsAny<FormSurfacePublicationSession>(),
            It.IsAny<SpeechAssistantFormSurfaceView>()), Times.Once);
        Assert.Single(scenario.TerminalSpeech.Invocations);
    }

    [Fact]
    public async Task RunAsync_WhenLocalCommitFails_StillFailsBeforeOptionalTerminalSpeechOrPublication()
    {
        var scenario = CreateScenario(
            successfulSubmission: true,
            evaluation: new FormVoiceCommandSessionTelemetryFixture(
                commitTask: Task.FromException(new IOException("synthetic local commit failure"))));

        await Assert.ThrowsAsync<IOException>(() => scenario.Runner.RunAsync(scenario.Context, CancellationToken.None));

        Assert.Empty(scenario.TerminalSpeech.Invocations);
        scenario.SurfaceController.Verify(c => c.TryPublishTerminal(It.IsAny<FormSurfacePublicationSession>(),
            It.IsAny<SpeechAssistantFormSurfaceView>()), Times.Never);
    }
}
