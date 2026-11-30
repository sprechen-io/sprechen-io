using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldApplyServiceTests))]
public sealed class FormVoiceCommandFieldApplyServiceTests
{
    [Fact]
    public async Task ApplyAsync_WhenInputIsNotCaptured_ReturnsContinueAndSpeaksRecoveryPrompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = FormVoiceCommandFieldApplyScenario.CreateSpeechWithGermanPromptPlayback();

        var apply = new FormVoiceCommandFieldApplyScenario("session-1", telemetry.Object, speechService.Object);

        var context = CreateContext(CreateMinimalContract(), new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter
            .Setup(i => i.TryApplyTranscriptAsync("ungueltig"))
            .ReturnsAsync(new FormInputResult(ValueCaptured: false, Violations: []));

        var turn = apply.PrepareTurn(context, interpreter.Object, field);
        var result = await apply.ApplyAsync(turn, "ungueltig", sttConfidencePercent: null);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.Verify(t => t.TrackFieldAttempt(apply.Session, field.FieldId, InputModes.Voice, false, null), Times.Once);
        speechService.VerifyAll();
        interpreter.VerifyAll();
        apply.Router.VerifyNoOtherCalls();
        apply.SubmissionService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyAsync_WhenConstraintViolationOccurs_ReturnsContinueAndSpeaksViolationPrompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = FormVoiceCommandFieldApplyScenario.CreateSpeechWithGermanPromptPlayback();

        var apply = new FormVoiceCommandFieldApplyScenario("session-2", telemetry.Object, speechService.Object);

        var context = CreateContext(CreateMinimalContract(), new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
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

        var turn = apply.PrepareTurn(context, interpreter.Object, field);
        var result = await apply.ApplyAsync(turn, "max", sttConfidencePercent: null);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.Verify(t => t.TrackFieldAttempt(apply.Session, field.FieldId, InputModes.Voice, true, null), Times.Once);
        telemetry.Verify(t => t.TrackConstraintViolation(
            apply.Session,
            field.FieldId,
            violation.Code,
            violation.Severity,
            violation.Scope,
            violation.FieldGroupId,
            TelemetryErrorTriggers.UserInput), Times.Once);
        speechService.VerifyAll();
        interpreter.VerifyAll();
        apply.Router.VerifyNoOtherCalls();
        apply.SubmissionService.VerifyNoOtherCalls();
    }
}
