using Sprechen.Speech.TestDoubles;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldConfirmationCaptureFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldApplyServiceTests))]
public sealed class FormVoiceCommandFieldApplyServiceConfidenceTests
{
    [Fact]
    public async Task ApplyAsync_WhenSttConfidenceIsBelowConfirmThreshold_ReturnsContinueWithoutApplyingTranscript()
    {
        var spokenPrompts = new List<string>();
        var speechService = FormVoiceCommandFieldApplyScenario.CreateSpeechWithGermanPromptPlayback(spokenPrompts.Add);
        // Das Codefeld bleibt unterhalb der Bestätigungsschwelle gesperrt; die Ausnahme für Freitext gilt hier nicht.
        var (result, interpreter, telemetry, apply) =
            await ApplyCodeFieldBelowConfirmThresholdAsync("session-4", speechService, "max", confidencePercent: 64);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        // Die angeforderten Rückmeldungen dürfen das verworfene Transkript nicht enthalten.
        Assert.NotEmpty(spokenPrompts);
        Assert.DoesNotContain(spokenPrompts, prompt => prompt.Contains("max", StringComparison.OrdinalIgnoreCase));
        interpreter.VerifyNoOtherCalls();
        telemetry.VerifyAll();
        speechService.VerifyAll();
        apply.Router.VerifyNoOtherCalls();
        apply.SubmissionService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(InputMode.Voice)]
    [InlineData(InputMode.Digits)]
    public async Task ApplyAsync_WhenNonSpellingCaptureIsRejected_UsesUnchangedGatePathWithoutEscalationCue(InputMode mode)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateLooseSpeechWithConfirmationAndFeedback();

        var earconPlayer = new Mock<IEarconPlayer>(MockBehavior.Loose);
        var apply = new FormVoiceCommandFieldApplyScenario(
            "session-nonspelling", telemetry.Object, speechService.Object, earconPlayer.Object);

        var context = CreateConfidenceContext();
        // Das Codefeld verhindert, dass die Freitextausnahme die Ablehnung wegen niedriger Konfidenz umgeht.
        var field = CreateFieldSnapshot(codeStyle: true);
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        var turn = apply.PrepareTurn(context, interpreter.Object, field);
        var result = await apply.ApplyAsync(turn, "h a u s", sttConfidencePercent: 40, expectedInputMode: mode);

        Assert.True(result.ShouldContinue);
        earconPlayer.Verify(e => e.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()), Times.Never);
        interpreter.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyAsync_WhenSttConfidenceEqualsConfirmThreshold_AppliesTranscriptAndTracksConfidencePercent()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = FormVoiceCommandFieldApplyScenario.CreateSpeechWithGermanPromptPlayback();

        var apply = new FormVoiceCommandFieldApplyScenario("session-5", telemetry.Object, speechService.Object);

        var context = CreateConfidenceContext();
        var field = CreateFieldSnapshot();

        ExpectFailedRecognition(telemetry, apply.Session, field.FieldId, 65, FormVoiceCommandFieldErrorCodes.UnrecognizedInput);

        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter
            .Setup(i => i.TryApplyTranscriptAsync("max"))
            .ReturnsAsync(new FormInputResult(ValueCaptured: false, Violations: []));
        var turn = apply.PrepareTurn(context, interpreter.Object, field);
        var result = await apply.ApplyAsync(turn, "max", sttConfidencePercent: 65);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        interpreter.VerifyAll();
        telemetry.VerifyAll();
        speechService.VerifyAll();
        apply.Router.VerifyNoOtherCalls();
        apply.SubmissionService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyAsync_WhenContractOverridesSttThresholds_UsesContractThresholds()
    {
        var speechService = FormVoiceCommandFieldApplyScenario.CreateSpeechWithGermanPromptPlayback();
        var profile = new FormVoiceProfile
        {
            SttMinConfidenceToAccept = 95,
            SttMinConfidenceToConfirm = 75
        };
        // Am Codefeld gilt die im Vertrag gesetzte Bestätigungsschwelle ohne Freitextausnahme.
        var (result, interpreter, telemetry, apply) =
            await ApplyCodeFieldBelowConfirmThresholdAsync("session-5b", speechService, "max", confidencePercent: 74, profile: profile);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        interpreter.VerifyNoOtherCalls();
        telemetry.VerifyAll();
        speechService.VerifyAll();
        apply.Router.VerifyNoOtherCalls();
        apply.SubmissionService.VerifyNoOtherCalls();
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
        var speechService = CreateLooseSpeechWithConfirmationAndFeedback();

        var apply = new FormVoiceCommandFieldApplyScenario("session-strict", telemetry.Object, speechService.Object);

        var context = CreateConfidenceContext();
        var field = CreateFieldSnapshot(
            codeStyle: codeStyle,
            valueTypeKind: valueTypeKind,
            speakValueInConfirmation: speakValueInConfirmation);

        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        var turn = apply.PrepareTurn(context, interpreter.Object, field);
        var result = await apply.ApplyAsync(turn, "hallo", sttConfidencePercent: 50);

        Assert.True(result.ShouldContinue, scenario);
        interpreter.VerifyNoOtherCalls();
        apply.Router.VerifyNoOtherCalls();
        apply.SubmissionService.VerifyNoOtherCalls();
    }

    private static FormVoiceCommandContext CreateConfidenceContext(FormVoiceProfile? profile = null) =>
        CreateContext(CreateMinimalContract(formVoiceProfile: profile), new VoiceDialogSettings { MaxRetries = 0 }, []);

    private static async Task<(
        FormVoiceCommandFieldHandlingResult Result,
        Mock<IFormDialogRuntime> Interpreter,
        Mock<IEvaluationTelemetry> Telemetry,
        FormVoiceCommandFieldApplyScenario Apply)> ApplyCodeFieldBelowConfirmThresholdAsync(
        string sessionId,
        Mock<IFormVoiceCommandSpeechService> speechService,
        string transcript,
        int confidencePercent,
        FormVoiceProfile? profile = null)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var apply = new FormVoiceCommandFieldApplyScenario(sessionId, telemetry.Object, speechService.Object);
        var context = CreateConfidenceContext(profile);
        var field = CreateFieldSnapshot(codeStyle: true);
        ExpectFailedRecognition(
            telemetry, apply.Session, field.FieldId, confidencePercent, FormVoiceCommandFieldErrorCodes.LowSttConfidence);

        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        var turn = apply.PrepareTurn(context, interpreter.Object, field);
        var result = await apply.ApplyAsync(turn, transcript, sttConfidencePercent: confidencePercent);
        return (result, interpreter, telemetry, apply);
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
