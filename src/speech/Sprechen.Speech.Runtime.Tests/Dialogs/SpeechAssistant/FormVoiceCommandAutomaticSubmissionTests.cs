using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandAutomaticSubmissionTests
{
    [Fact]
    public async Task RunAsync_WithoutFocusedFieldAndAutoAdvanceDisabled_SubmitsOnceAfterValidation()
    {
        var application = CreateOneFieldApplication();
        var context = new FormVoiceCommandContext(
            new FormVoiceCommandSessionIdentity("de", "one-field", "one-field", ["Okay"]),
            new FormVoiceCommandSelectionContext(
                new VoiceDialogSettings { AutoAdvanceAfterCommit = false },
                application, ImmutableHashSet<string>.Empty, application.Forms[0], CreateRequiredOneFieldContract()),
            new FormVoiceCommandValueSnapshot(ImmutableDictionary<string, string>.Empty, SharedAdoptions: []));
        var evaluationSession = new EvaluationSession("test-session", EvaluationChannel.Voice, "one-field", "one-field");
        var runtime = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        runtime.Setup(r => r.GetFocusedFieldIdAsync()).ReturnsAsync((string?)null);
        runtime.Setup(r => r.GetSurfaceFieldValuesAsync()).ReturnsAsync(ImmutableDictionary<string, FormSurfaceFieldValue>.Empty);
        runtime.Setup(r => r.GetDetailedStatusSnapshotAsync()).ReturnsAsync(new FormDetailedStatusSnapshot([], []));
        var submission = new MockSequence();
        runtime.InSequence(submission).Setup(r => r.TryApplySubmitAttemptRulesAsync()).ReturnsAsync([]);
        runtime.InSequence(submission).Setup(r => r.ValidateAllAsync()).ReturnsAsync([]);

        var telemetry = Mock.Of<IEvaluationTelemetry>();
        var (coordinator, surfacePublisher) = AutomaticSubmissionTestSetup.Create(telemetry);

        var result = await coordinator.RunAsync(
            context, runtime.Object, evaluationSession, new FormVoiceCommandStateTracker(telemetry, evaluationSession),
            surfacePublisher.BuildProjection(context), surfacePublisher.BeginSession(), CancellationToken.None);

        Assert.Equal(new FormVoiceCommandSessionRunResult(EvaluationOutcome.Submitted, DialogResult: null, FormSurfaceStage.Submitted), result);
        runtime.Verify(r => r.TryApplySubmitAttemptRulesAsync(), Times.Once);
        runtime.Verify(r => r.ValidateAllAsync(), Times.Once);
        runtime.Verify(r => r.GetFocusedFieldAsync(), Times.Never);
    }
}


file static class AutomaticSubmissionTestSetup
{
    internal static (FormVoiceCommandFieldCoordinator Coordinator, FormVoiceCommandSessionSurfacePublisher SurfacePublisher)
        Create(IEvaluationTelemetry telemetry)
    {
        var speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict).Object;
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict).Object;
        var surfacePublisher = new FormVoiceCommandSessionSurfacePublisher(
            new Sprechen.Contracts.FormSurfaces.FormSurfaceDefinitionBuilder(),
            new SpeechAssistantFormSurfacePublication(new FormSurfaceSnapshotAssembler(), new SpeechAssistantFormSurfaceStore()));
        var coordinator = new FormVoiceCommandFieldCoordinator(
            Mock.Of<IFormVoiceCommandPromptService>(),
            new FormVoiceCommandSubmissionService(telemetry, speech),
            FormVoiceCommandFieldInteractionTestFactory.CreateForDialog(telemetry, speech, router),
            surfacePublisher,
            new FormVoiceCommandSessionResultFactory(),
            new FormClosingReviewTurnFlow(speech, new FormVoiceCommandGlobalCommandExecutionService(telemetry, router)));
        return (coordinator, surfacePublisher);
    }
}
