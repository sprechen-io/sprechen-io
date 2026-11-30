using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldConfirmationCaptureFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldApplyServiceTests))]
public sealed class FormVoiceCommandFieldApplyServiceConfirmationTests
{
    [Fact]
    public async Task ApplyAsync_WhenInputIsValid_ContinuesWithConfirmationDecision()
    {
        const string transcript = "max mustermann";
        var scenario = new FormVoiceCommandAffirmativeApplyScenario("session-3", transcript);

        var result = await scenario.ApplyAsync(sttConfidencePercent: null);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        scenario.VerifyContinuedWithFieldAttempt();
    }

    [Fact]
    public async Task ApplyAsync_AfterErrorPromptRelisten_AppliesCapturedValueWithoutThrowing()
    {
        // Dieselbe Folge wie nach einer unverstandenen Mengenoption: Fehleransage,
        // erneutes Zuhören, dann ausdrückliche Übernahme des schon gesammelten Werts.
        const string transcript = "Musik, Weltraum";
        var scenario = new FormVoiceCommandAffirmativeApplyScenario("session-error-relisten-apply", transcript);
        var stateTracker = scenario.StateTracker;
        stateTracker.BeginErrorPrompt();
        stateTracker.BeginListening();
        Assert.Equal(DialogMicroStateIds.Listening, stateTracker.CurrentMicroState);

        var result = await scenario.ApplyAsync(sttConfidencePercent: 96);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        scenario.VerifyAppliedAndMovedFocusOnce();
    }

    [Fact]
    public Task ApplyAsync_WhenSttConfidenceIsUncertain_AndConfirmationIsUndecided_DoesNotAdvanceFocus()
        => AssertUndecidedConfirmationDoesNotAdvanceFocusAsync(70, "session-6");

    [Fact]
    public Task ApplyAsync_WhenSttConfidenceIsSufficient_AndConfirmationIsUndecided_DoesNotAdvanceFocus()
        => AssertUndecidedConfirmationDoesNotAdvanceFocusAsync(90, "session-7");

    private static async Task AssertUndecidedConfirmationDoesNotAdvanceFocusAsync(
        int confidencePercent,
        string sessionId)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = CreateSpeechWithoutConfirmation();

        var apply = new FormVoiceCommandFieldApplyScenario(sessionId, telemetry.Object, speechService.Object);

        var context = CreateContext(CreateMinimalContract(), new VoiceDialogSettings { MaxRetries = 0 }, []);
        var field = CreateFieldSnapshot();

        ExpectUnansweredConfirmation(telemetry, apply.Session, field.FieldId, confidencePercent);

        var interpreter = CreateCapturedValueInterpreter("max mustermann", MockBehavior.Strict);

        var turn = apply.PrepareTurn(context, interpreter.Object, field);
        var result = await apply.ApplyAsync(turn, "max mustermann", sttConfidencePercent: confidencePercent);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Never);
        interpreter.VerifyAll();
        telemetry.VerifyAll();
        speechService.VerifyAll();
        apply.Router.VerifyNoOtherCalls();
        apply.SubmissionService.VerifyNoOtherCalls();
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
        speechService.SetupValueCapture()
            .ReturnsCapture(
                (prompt, _, _, onStartListening, _, _, _, _) =>
                {
                    capturedConfirmationPrompts.Add(prompt);
                    onStartListening();
                    return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("ja", null));
                });

        var apply = new FormVoiceCommandFieldApplyScenario($"session-freetext-{iso}", telemetry.Object, speechService.Object);

        var context = SpellingWorkflowTestFactory.CreateContext(iso);
        var field = CreateFieldSnapshot();

        var interpreter = CreateCapturedValueInterpreter("hallo", MockBehavior.Loose);
        interpreter
            .Setup(i => i.TryMoveFocusNextAsync())
            .ReturnsAsync(true);
        interpreter
            .Setup(i => i.GetFocusedFieldAsync())
            .ReturnsAsync(field);

        var turn = apply.PrepareTurn(context, interpreter.Object, field);
        var result = await apply.ApplyAsync(turn, "hallo", sttConfidencePercent: 50);

        Assert.True(result.ShouldContinue);
        interpreter.Verify(i => i.TryApplyTranscriptAsync("hallo"), Times.Once);
        Assert.NotEmpty(capturedConfirmationPrompts);
        Assert.Contains(capturedConfirmationPrompts, prompt => prompt.Contains("hallo", StringComparison.OrdinalIgnoreCase));
    }
}
