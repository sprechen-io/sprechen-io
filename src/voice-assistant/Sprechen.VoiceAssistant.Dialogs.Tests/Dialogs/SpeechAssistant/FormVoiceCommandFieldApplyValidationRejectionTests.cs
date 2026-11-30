using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

// Prüft die oneOf-Validierung mit dem echten Formularinterpreter und die Übergabe des Fehlers an den Rückfragedialog.
// Die Sprachausgabe wird simuliert; geprüft werden der angeforderte Text und die Telemetrieaufrufe.
public sealed class FormVoiceCommandFieldApplyValidationRejectionTests
{
    [Fact]
    public async Task TryApplyTranscript_WhenOneOfValueOutOfSet_ProducesViolationThroughRealApplyPath()
    {
        var contract = OneOfColorFieldFixture.CreateOneOfContract();
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        // „Gelb“ ist als Text lesbar, gehört aber nicht zu den drei erlaubten Farben.
        var inputResult = await interpreter.TryApplyTranscriptAsync("Gelb");

        Assert.True(inputResult.ValueCaptured);
        var violation = Assert.Single(inputResult.Violations);
        Assert.Equal("colorOneOf", violation.ConstraintId);
        Assert.Equal("colorField", violation.FieldId);
    }

    [Fact]
    public async Task ApplyAsync_WhenOneOfValueOutOfSet_ReturnsContinueAndSpeaksViolationPrompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var spokenPrompts = new List<string>();
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, VoiceDialogSettings, CancellationToken>((prompt, _, _, _) =>
            {
                spokenPrompts.Add(prompt);
                return Task.CompletedTask;
            });

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = FormVoiceCommandFieldApplyFixture.CreateService(
            telemetry.Object, speechService.Object, router.Object, submissionService.Object,
            spellingEarconPlayer: Mock.Of<IEarconPlayer>());

        var contract = OneOfColorFieldFixture.CreateOneOfContract();
        var context = NameFieldFormTestFixture.CreateContext(
            contract, new VoiceDialogSettings { MaxRetries = 0 }, sharedAdoptions: []);
        var field = OneOfColorFieldFixture.CreateColorFieldSnapshot();
        var session = new EvaluationSession("validation-reject-session", EvaluationChannel.Voice, "app", "app/current");

        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        FormVoiceCommandFieldApplyFixture.PrepareTrackerForApply(stateTracker, field.FieldGroupId);

        var result = await service.ApplyCapturedTranscriptAsync(
            FormVoiceCommandFieldTurnContextTestExtensions.CreateApplyTurnContext(
                context, interpreter, field, session, stateTracker),
            expectedInputMode: InputMode.Voice,
            transcriptForApply: "Gelb",
            sttConfidencePercent: null,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);

        telemetry.Verify(
            t => t.TrackConstraintViolation(
                session,
                "colorField",
                "form.oneOf.invalid",
                SeverityLevels.Error,
                It.IsAny<string>(),
                It.IsAny<string?>(),
                TelemetryErrorTriggers.UserInput),
            Times.Once);

        var violationPrompt = Assert.Single(spokenPrompts);
        Assert.Contains("Farbe", violationPrompt, StringComparison.Ordinal);

        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }
}
