using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldApplyServiceTests))]
public sealed class FormVoiceCommandFieldApplyServiceSpellingEscalationTests
{
    [Fact]
    public async Task ApplyAsync_WhenSpellingCaptureIsRejected_PlaysEscalationCueAndEntersReadbackRepair()
    {
        // Bei unzureichender Konfidenz im Buchstabiermodus wird das Signal für eine nötige Klärung angefordert.
        var capture = new RejectedSpellingCaptureFixture("session-spelling", new SpeechCaptureResult(string.Empty, null));
        var result = await capture.ApplyAsync("h a u s", confidence: 40);

        Assert.True(result.ShouldContinue);
        capture.EarconPlayer.Verify(e => e.PlayAsync(EarconId.ValidationAmbiguous, It.IsAny<CancellationToken>()), Times.Once);
    }

    // Ein wegen niedriger Konfidenz abgelehnter Wert darf in der Rückfrage nicht zur Übernahme angeboten werden.
    // Der Test prüft die Angebote zum Ändern und erneuten Buchstabieren im angeforderten Text.
    [Fact]
    public async Task ApplyAsync_WhenSpellingCaptureIsRejected_OffersOnlyExecutableRepairActions()
    {
        var capture = new RejectedSpellingCaptureFixture("session-spelling-offer", new SpeechCaptureResult(string.Empty, null));
        var result = await capture.ApplyAsync("h a u s", confidence: 40);

        Assert.True(result.ShouldContinue);
        Assert.NotEmpty(capture.CapturePrompts);
        Assert.Contains(
            capture.CapturePrompts,
            prompt => prompt.Contains("ändern", StringComparison.OrdinalIgnoreCase)
                && prompt.Contains("buchstabieren", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            capture.CapturePrompts,
            prompt => prompt.Contains("übernehmen", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ApplyAsync_WhenSpellingEscalationAnswerIsEdit_SpeaksCorrectionRequestedAndContinues()
    {
        var (result, spokenPrompts, interpreter) = await ApplyRejectedSpellingWithAnswerAsync("ändern");

        Assert.True(result.ShouldContinue);
        Assert.Contains(spokenPrompts, prompt => prompt.Contains("korrigierten Wert", StringComparison.Ordinal));
        interpreter.Verify(i => i.TryApplyTranscriptAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ApplyAsync_WhenSpellingEscalationAnswerIsSpellAgain_RepromptsWithoutCommitting()
    {
        var (result, spokenPrompts, interpreter) = await ApplyRejectedSpellingWithAnswerAsync("buchstabieren");

        Assert.True(result.ShouldContinue);
        Assert.Contains(spokenPrompts, prompt => prompt.Contains("korrigierten Wert", StringComparison.Ordinal));
        interpreter.Verify(i => i.TryApplyTranscriptAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ApplyAsync_WhenSpellingEscalationAnswerIsKeep_NeverCommitsTheRejectedValue()
    {
        var (result, _, interpreter) = await ApplyRejectedSpellingWithAnswerAsync("übernehmen");

        Assert.True(result.ShouldContinue);
        interpreter.Verify(i => i.TryApplyTranscriptAsync(It.IsAny<string>()), Times.Never);
    }

    // Die Antwort mit Aktivierungswort wird als globaler Befehl weitergeleitet und als solcher erfasst.
    [Fact]
    public async Task ApplyAsync_WhenSpellingEscalationAnswerIsAnchoredHelp_ExecutesTheCommand()
    {
        var (result, _, _, router, telemetry, stateTracker, helpPromptService) = await ApplyRejectedSpellingWithAnchoredCommandAsync(
            "befehl hilfe",
            GlobalCommandIds.Help,
            routerResult: null);

        Assert.True(result.ShouldContinue);
        router.Verify(
            r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Help),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        telemetry.Verify(
            t => t.TrackGlobalCommand(It.IsAny<EvaluationSession>(), CommandId.From(GlobalCommandIds.Help)),
            Times.Once);
        // Für den Hilfebefehl dürfen keine Reparatur- oder Fehlereinträge wegen niedriger Konfidenz entstehen.
        telemetry.Verify(
            t => t.TrackRepairAttempt(
                It.IsAny<EvaluationSession>(),
                "name",
                FormVoiceCommandFieldErrorCodes.LowSttConfidence),
            Times.Never);
        telemetry.Verify(
            t => t.TrackConstraintViolation(
                It.IsAny<EvaluationSession>(),
                "name",
                FormVoiceCommandFieldErrorCodes.LowSttConfidence,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string>()),
            Times.Never);
        // Der Hilfebefehl fordert weder automatische Hilfe noch eine erneute Erklärung der Feldstruktur an.
        helpPromptService.VerifyNoOtherCalls();
        Assert.False(stateTracker.ConsumeStructuralTeachingReteach("name"));
    }

    [Fact]
    public async Task ApplyAsync_WhenSpellingEscalationAnswerIsAnchoredCancel_ExecutesTheCommand()
    {
        var expectedDialogResult = VoiceCommandDialogResult.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var (result, _, _, router, telemetry, stateTracker, helpPromptService) = await ApplyRejectedSpellingWithAnchoredCommandAsync(
            "befehl abbrechen",
            GlobalCommandIds.Cancel,
            expectedDialogResult);

        Assert.Same(expectedDialogResult, result.DialogResult);
        router.Verify(
            r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Cancel),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        telemetry.Verify(
            t => t.TrackRepairAttempt(
                It.IsAny<EvaluationSession>(),
                "name",
                FormVoiceCommandFieldErrorCodes.LowSttConfidence),
            Times.Never);
        helpPromptService.VerifyNoOtherCalls();
        Assert.False(stateTracker.ConsumeStructuralTeachingReteach("name"));
    }

    // Ohne Aktivierungswort bleibt „hilfe“ in diesem Dialog ohne Befehlsausführung; die Antwort wird als unverstanden behandelt.
    [Fact]
    public async Task ApplyAsync_WhenSpellingEscalationAnswerIsBareHelp_StaysUnexecuted()
    {
        var (result, spokenPrompts, _, router, telemetry, _, _) = await ApplyRejectedSpellingWithAnchoredCommandAsync(
            "hilfe",
            expectedCommandId: null,
            routerResult: null);

        Assert.True(result.ShouldContinue);
        router.VerifyNoOtherCalls();
        telemetry.Verify(
            t => t.TrackGlobalCommand(It.IsAny<EvaluationSession>(), It.IsAny<string>()),
            Times.Never);
        telemetry.Verify(
            t => t.TrackRepairAttempt(
                It.IsAny<EvaluationSession>(),
                "name",
                FormVoiceCommandFieldErrorCodes.UnrecognizedInput),
            Times.Once);
        Assert.Contains(spokenPrompts, prompt => prompt.Contains("nicht verstanden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ApplyAsync_WhenSpellingCaptureOnTextFieldIsAtAboutFiftyPercent_StaysStrictAndEscalates()
    {
        // Die Freitextausnahme gilt nicht im Buchstabiermodus: Bei 50 Prozent Konfidenz bleibt die Wertübernahme aus.
        var capture = new RejectedSpellingCaptureFixture("session-spelling-text-50", new SpeechCaptureResult(string.Empty, null));
        var result = await capture.ApplyAsync("h a l l o", confidence: 50);

        Assert.True(result.ShouldContinue);
        capture.EarconPlayer.Verify(e => e.PlayAsync(EarconId.ValidationAmbiguous, It.IsAny<CancellationToken>()), Times.Once);
        capture.Interpreter.Verify(i => i.TryApplyTranscriptAsync(It.IsAny<string>()), Times.Never);
    }

    private static async Task<(
        FormVoiceCommandFieldHandlingResult Result,
        List<string> SpokenPrompts,
        Mock<IFormDialogRuntime> Interpreter,
        Mock<IFormVoiceCommandGlobalCommandRouter> Router,
        Mock<IEvaluationTelemetry> Telemetry,
        FormVoiceCommandStateTracker StateTracker,
        Mock<IFormVoiceCommandPromptService> HelpPromptService)> ApplyRejectedSpellingWithAnchoredCommandAsync(
        string answer,
        string? expectedCommandId,
        VoiceCommandDialogResult? routerResult)
    {
        var capture = new RejectedSpellingCaptureFixture("session-spelling-command", new SpeechCaptureResult(answer, 90));
        if (expectedCommandId is not null)
        {
            capture.Router
                .Setup(r => r.TryHandleAsync(
                    CommandId.From(expectedCommandId),
                    It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(routerResult);
        }

        var helpPromptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict);
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings { MaxRetries = 0 },
            helpPromptService.Object,
            new Mock<IFormVoiceCommandDialogStateTracker>(MockBehavior.Loose).Object,
            capture.Interpreter.Object,
            "de");

        var result = await capture.ApplyAsync("h a u s", confidence: 40, autoHelp: autoHelp);
        return (result, capture.SpokenPrompts, capture.Interpreter, capture.Router, capture.Telemetry,
            capture.StateTracker, helpPromptService);
    }

    private static async Task<(
        FormVoiceCommandFieldHandlingResult Result,
        List<string> SpokenPrompts,
        Mock<IFormDialogRuntime> Interpreter)> ApplyRejectedSpellingWithAnswerAsync(string answer)
    {
        var capture = new RejectedSpellingCaptureFixture("session-spelling-answer", new SpeechCaptureResult(answer, 90));
        // Der Mock liefert beim Wechsel des Eingabemodus false und bildet damit einen unveränderten Modus ab.
        capture.Interpreter
            .Setup(i => i.GetFocusedFieldAsync())
            .ReturnsAsync(capture.Field);
        capture.Interpreter
            .Setup(i => i.TrySetFocusedFieldInputModeAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        var result = await capture.ApplyAsync("h a u s", confidence: 40);
        return (result, capture.SpokenPrompts, capture.Interpreter);
    }
}
