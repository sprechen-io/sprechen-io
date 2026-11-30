using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldApplyFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldApplyServiceTests))]
public sealed class FormVoiceCommandFieldApplyServiceTests
{
    [Fact]
    public async Task ApplyAsync_WhenInputIsNotCaptured_ReturnsContinueAndSpeaksRecoveryPrompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
        var session = new EvaluationSession("session-1", EvaluationChannel.Voice, "app", "app/current");
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter
            .Setup(i => i.TryApplyTranscriptAsync("ungueltig"))
            .ReturnsAsync(new FormInputResult(ValueCaptured: false, Violations: []));

        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        PrepareTrackerForApply(stateTracker, field.FieldGroupId);
        var autoHelp = CreateAutoHelpTracker(interpreter.Object);

        var result = await service.ApplyAsync(
            context,
            interpreter.Object,
            field,
            session,
            stateTracker,
            autoHelp,
            expectedInputMode: InputMode.Voice,
            transcriptForApply: "ungueltig",
            ambiguityTelemetry: null,
            sttConfidencePercent: null,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.Verify(t => t.TrackFieldAttempt(session, field.FieldId, InputModes.Voice, false, null), Times.Once);
        speechService.VerifyAll();
        interpreter.VerifyAll();
        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyAsync_WhenConstraintViolationOccurs_ReturnsContinueAndSpeaksViolationPrompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
        var session = new EvaluationSession("session-2", EvaluationChannel.Voice, "app", "app/current");
        var violation = new FormConstraintViolation(
            FieldId: field.FieldId,
            ConstraintId: "name.required",
            Severity: SeverityLevels.Error,
            Code: "required",
            Message: "Name fehlt.",
            Remediation: "Bitte Namen nennen.",
            Scope: ConstraintScopes.Field,
            FieldGroupId: null);

        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter
            .Setup(i => i.TryApplyTranscriptAsync("max"))
            .ReturnsAsync(new FormInputResult(ValueCaptured: true, Violations: [violation]));
        interpreter
            .Setup(i => i.GetValuesSnapshotAsync())
            .ReturnsAsync(ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        interpreter.As<IFormDialogPrivacyReadbackPolicy>()
            .Setup(i => i.IsSpellOutAllowedInConfirmationAsync("name"))
            .ReturnsAsync(true);

        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        PrepareTrackerForApply(stateTracker, field.FieldGroupId);
        var autoHelp = CreateAutoHelpTracker(interpreter.Object);

        var result = await service.ApplyAsync(
            context,
            interpreter.Object,
            field,
            session,
            stateTracker,
            autoHelp,
            expectedInputMode: InputMode.Voice,
            transcriptForApply: "max",
            ambiguityTelemetry: null,
            sttConfidencePercent: null,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.Verify(t => t.TrackFieldAttempt(session, field.FieldId, InputModes.Voice, true, null), Times.Once);
        telemetry.Verify(t => t.TrackConstraintViolation(
            session,
            field.FieldId,
            violation.Code,
            violation.Severity,
            violation.Scope,
            violation.FieldGroupId,
            TelemetryErrorTriggers.UserInput), Times.Once);
        speechService.VerifyAll();
        interpreter.VerifyAll();
        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }
}
