using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldApplyFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldConfirmationCaptureFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldApplyServiceTests))]
public sealed class FormVoiceCommandFieldApplyServiceConfirmationTests
{
    [Fact]
    public async Task ApplyAsync_WhenInputIsValid_ContinuesWithConfirmationDecision()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateSpeechWithAffirmativeConfirmation();

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
        var session = new EvaluationSession("session-3", EvaluationChannel.Voice, "app", "app/current");
        var interpreter = CreateCapturedValueInterpreter("max mustermann", MockBehavior.Strict);
        interpreter
            .Setup(i => i.TryMoveFocusNextAsync())
            .ReturnsAsync(true);
        interpreter
            .Setup(i => i.GetFocusedFieldAsync())
            .ReturnsAsync(field);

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
            transcriptForApply: "max mustermann",
            ambiguityTelemetry: null,
            sttConfidencePercent: null,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.Verify(t => t.TrackFieldAttempt(session, field.FieldId, InputModes.Voice, true, null), Times.Once);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Once);
        interpreter.VerifyAll();
        speechService.VerifyAll();
        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyAsync_AfterErrorPromptRelisten_AppliesCapturedValueWithoutThrowing()
    {
        // Dieselbe Folge wie nach einer unverstandenen Mengenoption: Fehleransage,
        // erneutes Zuhören, dann ausdrückliche Übernahme des schon gesammelten Werts.
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateSpeechWithAffirmativeConfirmation();

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
        var session = new EvaluationSession("session-error-relisten-apply", EvaluationChannel.Voice, "app", "app/current");
        var interpreter = CreateCapturedValueInterpreter("Musik, Weltraum", MockBehavior.Strict);
        interpreter
            .Setup(i => i.TryMoveFocusNextAsync())
            .ReturnsAsync(true);
        interpreter
            .Setup(i => i.GetFocusedFieldAsync())
            .ReturnsAsync(field);

        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        PrepareTrackerForApply(stateTracker, field.FieldGroupId);
        stateTracker.BeginErrorPrompt();
        stateTracker.BeginListening();
        Assert.Equal(DialogMicroStateIds.Listening, stateTracker.CurrentMicroState);
        var autoHelp = CreateAutoHelpTracker(interpreter.Object);

        var result = await service.ApplyAsync(
            context,
            interpreter.Object,
            field,
            session,
            stateTracker,
            autoHelp,
            expectedInputMode: InputMode.Voice,
            transcriptForApply: "Musik, Weltraum",
            ambiguityTelemetry: null,
            sttConfidencePercent: 96,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        interpreter.Verify(i => i.TryApplyTranscriptAsync("Musik, Weltraum"), Times.Once);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Once);
    }

    [Fact]
    public async Task ApplyAsync_WhenSttConfidenceIsUncertain_AndConfirmationIsUndecided_DoesNotAdvanceFocus()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = CreateSpeechWithoutConfirmation();

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
        var session = new EvaluationSession("session-6", EvaluationChannel.Voice, "app", "app/current");

        ExpectUnansweredConfirmation(telemetry, session, field.FieldId, 70);

        var interpreter = CreateCapturedValueInterpreter("max mustermann", MockBehavior.Strict);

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
            transcriptForApply: "max mustermann",
            ambiguityTelemetry: null,
            sttConfidencePercent: 70,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Never);
        interpreter.VerifyAll();
        telemetry.VerifyAll();
        speechService.VerifyAll();
        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyAsync_WhenSttConfidenceIsSufficient_AndConfirmationIsUndecided_DoesNotAdvanceFocus()
    {
        // Auch bei hoher Konfidenz darf die ausbleibende Bestätigung den Fokus nicht weiterschalten.
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = CreateSpeechWithoutConfirmation();

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();
        var session = new EvaluationSession("session-7", EvaluationChannel.Voice, "app", "app/current");

        ExpectUnansweredConfirmation(telemetry, session, field.FieldId, 90);

        var interpreter = CreateCapturedValueInterpreter("max mustermann", MockBehavior.Strict);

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
            transcriptForApply: "max mustermann",
            ambiguityTelemetry: null,
            sttConfidencePercent: 90,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Never);
        interpreter.VerifyAll();
        telemetry.VerifyAll();
        speechService.VerifyAll();
        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task ApplyAsync_WhenFreeTextDictationIsBelowConfirmThreshold_AcceptsAndReadsTheValueBack(string iso)
    {
        // Freitext wird bei 50 Prozent Konfidenz zur Bestätigung weitergegeben.
        // Der angeforderte Bestätigungstext muss den Wert in allen fünf geprüften Sprachen enthalten.
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var capturedConfirmationPrompts = new List<string>();
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>(
                (prompt, _, _, onStartListening, _, _, _, _) =>
                {
                    capturedConfirmationPrompts.Add(prompt);
                    onStartListening();
                    return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("ja", null));
                });

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var context = SpellingWorkflowTestFactory.CreateContext(iso);
        var field = CreateFieldSnapshot();
        var session = new EvaluationSession($"session-freetext-{iso}", EvaluationChannel.Voice, "app", "app/current");

        var interpreter = CreateCapturedValueInterpreter("hallo", MockBehavior.Loose);
        interpreter
            .Setup(i => i.TryMoveFocusNextAsync())
            .ReturnsAsync(true);
        interpreter
            .Setup(i => i.GetFocusedFieldAsync())
            .ReturnsAsync(field);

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
            transcriptForApply: "hallo",
            ambiguityTelemetry: null,
            sttConfidencePercent: 50,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        interpreter.Verify(i => i.TryApplyTranscriptAsync("hallo"), Times.Once);
        Assert.NotEmpty(capturedConfirmationPrompts);
        Assert.Contains(capturedConfirmationPrompts, prompt => prompt.Contains("hallo", StringComparison.OrdinalIgnoreCase));
    }
}
