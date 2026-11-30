using Sprechen.Speech.TestDoubles;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldApplyFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldApplyServiceTests))]
public sealed class FormVoiceCommandFieldApplyServiceConfidenceTests
{
    [Fact]
    public async Task ApplyAsync_WhenSttConfidenceIsBelowConfirmThreshold_ReturnsContinueWithoutApplyingTranscript()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var spokenPrompts = new List<string>();
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, VoiceDialogSettings, CancellationToken>((text, _, _, _) => spokenPrompts.Add(text))
            .Returns(Task.CompletedTask);

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        // Das Codefeld bleibt unterhalb der Bestätigungsschwelle gesperrt; die Ausnahme für Freitext gilt hier nicht.
        var field = CreateFieldSnapshot(codeStyle: true);
        var session = new EvaluationSession("session-4", EvaluationChannel.Voice, "app", "app/current");

        ExpectFailedRecognition(telemetry, session, field.FieldId, 64, FormVoiceCommandFieldErrorCodes.LowSttConfidence);

        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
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
            sttConfidencePercent: 64,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        // Die angeforderten Rückmeldungen dürfen das verworfene Transkript nicht enthalten.
        Assert.NotEmpty(spokenPrompts);
        Assert.DoesNotContain(spokenPrompts, prompt => prompt.Contains("max", StringComparison.OrdinalIgnoreCase));
        interpreter.VerifyNoOtherCalls();
        telemetry.VerifyAll();
        speechService.VerifyAll();
        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(InputMode.Voice)]
    [InlineData(InputMode.Digits)]
    public async Task ApplyAsync_WhenNonSpellingCaptureIsRejected_UsesUnchangedGatePathWithoutEscalationCue(InputMode mode)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var earconPlayer = new Mock<IEarconPlayer>(MockBehavior.Loose);
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object, earconPlayer.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        // Das Codefeld verhindert, dass die Freitextausnahme die Ablehnung wegen niedriger Konfidenz umgeht.
        var field = CreateFieldSnapshot(codeStyle: true);
        var session = new EvaluationSession("session-nonspelling", EvaluationChannel.Voice, "app", "app/current");
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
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
            expectedInputMode: mode,
            transcriptForApply: "h a u s",
            ambiguityTelemetry: null,
            sttConfidencePercent: 40,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        earconPlayer.Verify(e => e.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()), Times.Never);
        interpreter.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyAsync_WhenSttConfidenceEqualsConfirmThreshold_AppliesTranscriptAndTracksConfidencePercent()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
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
        var session = new EvaluationSession("session-5", EvaluationChannel.Voice, "app", "app/current");

        ExpectFailedRecognition(telemetry, session, field.FieldId, 65, FormVoiceCommandFieldErrorCodes.UnrecognizedInput);

        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter
            .Setup(i => i.TryApplyTranscriptAsync("max"))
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
            transcriptForApply: "max",
            ambiguityTelemetry: null,
            sttConfidencePercent: 65,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        interpreter.VerifyAll();
        telemetry.VerifyAll();
        speechService.VerifyAll();
        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyAsync_WhenContractOverridesSttThresholds_UsesContractThresholds()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var contract = CreateMinimalContract(formVoiceProfile: new FormVoiceProfile
        {
            SttMinConfidenceToAccept = 95,
            SttMinConfidenceToConfirm = 75
        });
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        // Am Codefeld gilt die im Vertrag gesetzte Bestätigungsschwelle ohne Freitextausnahme.
        var field = CreateFieldSnapshot(codeStyle: true);
        var session = new EvaluationSession("session-5b", EvaluationChannel.Voice, "app", "app/current");

        ExpectFailedRecognition(telemetry, session, field.FieldId, 74, FormVoiceCommandFieldErrorCodes.LowSttConfidence);

        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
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
            sttConfidencePercent: 74,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        interpreter.VerifyNoOtherCalls();
        telemetry.VerifyAll();
        speechService.VerifyAll();
        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false, ValueTypeKinds.String, false, "privacy-masked free text (P2a)")]
    [InlineData(true, ValueTypeKinds.String, true, "code field (P2b)")]
    [InlineData(false, ValueTypeKinds.Integer, true, "constrained number")]
    [InlineData(false, ValueTypeKinds.Boolean, true, "constrained boolean")]
    public async Task ApplyAsync_WhenNonRelaxableFieldIsBelowConfirmThreshold_StaysStrict(
        bool codeStyle,
        string valueTypeKind,
        bool speakValueInConfirmation,
        string scenario)
    {
        // Die vier Fälle prüfen die Ablehnung bei maskiertem Freitext sowie Code-, Ganzzahl- und Wahrheitswertfeldern.
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var service = CreateService(telemetry.Object, speechService.Object, router.Object, submissionService.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot(
            codeStyle: codeStyle,
            valueTypeKind: valueTypeKind,
            speakValueInConfirmation: speakValueInConfirmation);
        var session = new EvaluationSession("session-strict", EvaluationChannel.Voice, "app", "app/current");

        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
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

        Assert.True(result.ShouldContinue, scenario);
        interpreter.VerifyNoOtherCalls();
        router.VerifyNoOtherCalls();
        submissionService.VerifyNoOtherCalls();
    }

    private static void ExpectFailedRecognition(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session,
        string fieldId,
        int confidence,
        string repairCode)
    {
        telemetry
            .Setup(t => t.TrackFieldAttempt(
                session,
                fieldId,
                InputModes.Voice,
                false,
                It.Is<int?>(value => value == confidence)));
        telemetry
            .Setup(t => t.TrackConstraintViolation(
                session,
                fieldId,
                repairCode,
                SeverityLevels.Warning,
                TelemetryErrorTriggers.SystemRecognition));
        telemetry
            .Setup(t => t.TrackRepairAttempt(
                session,
                fieldId,
                repairCode));
        telemetry
            .Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
    }
}
