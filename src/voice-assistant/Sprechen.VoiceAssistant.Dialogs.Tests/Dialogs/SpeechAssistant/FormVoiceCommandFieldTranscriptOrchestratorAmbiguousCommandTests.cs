using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptOrchestratorTestFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestCapture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestField;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldTranscriptOrchestratorCaptureTests))]
public sealed class FormVoiceCommandFieldTranscriptOrchestratorAmbiguousCommandTests
{
    // Eine Hilfsanfrage mit Aktivierungswort wird während der Bestätigungsfrage als neuer Befehl behandelt.
    // Die ursprüngliche Äußerung erhält keinen Annahmeeintrag.
    [Fact]
    public async Task OrchestrateAsync_WhenAmbiguousCommandQuestionAnsweredWithAnchoredHelp_ExecutesTheCommand()
    {
        var (result, telemetry, router, confirmationPrompts, stateTracker, helpPromptService) = await RunAmbiguousCommandTurnAsync(
            "befehl hilfe",
            router =>
            {
                router
                    .Setup(r => r.TryHandleAsync(
                        CommandId.From(GlobalCommandIds.Help),
                        It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync((VoiceCommandDialogResult?)null);
            });

        Assert.True(result.HasFinalResult);
        Assert.True(result.FinalResult!.ShouldContinue);
        router.Verify(
            r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Help),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        telemetry.Verify(
            t => t.TrackGlobalCommand(It.IsAny<EvaluationSession>(), GlobalCommandIds.Help),
            Times.Once);
        telemetry.Verify(
            t => t.TrackCommandRecognitionFailure(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
        telemetry.Verify(
            t => t.TrackAmbiguityResolved(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                "accepted",
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
        // Die gespeicherten Texte enthalten die Frage nach zwei Optionen genau einmal.
        Assert.Equal(
            1,
            confirmationPrompts.Count(prompt => prompt.Contains("zwei Optionen", StringComparison.Ordinal)));
        // Der Hilfebefehl fordert weder automatische Hilfe noch eine erneute Strukturerklärung an.
        helpPromptService.VerifyNoOtherCalls();
        Assert.False(stateTracker.ConsumeStructuralTeachingReteach("name"));
    }

    [Fact]
    public async Task OrchestrateAsync_WhenAmbiguousCommandQuestionAnsweredWithAnchoredCancel_ExecutesTheCommand()
    {
        var expectedDialogResult = VoiceCommandDialogResult.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var (result, telemetry, router, _, _, _) = await RunAmbiguousCommandTurnAsync(
            "befehl abbrechen",
            router =>
            {
                router
                    .Setup(r => r.TryHandleAsync(
                        CommandId.From(GlobalCommandIds.Cancel),
                        It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(expectedDialogResult);
            });

        Assert.True(result.HasFinalResult);
        Assert.Same(expectedDialogResult, result.FinalResult!.DialogResult);
        router.Verify(
            r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Cancel),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        telemetry.Verify(
            t => t.TrackCommandRecognitionFailure(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
        telemetry.Verify(
            t => t.TrackAmbiguityResolved(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                "accepted",
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
    }

    // Die Antwort „ja“ bestätigt den ursprünglichen Weiter-Befehl samt Annahmeeintrag.
    [Fact]
    public async Task OrchestrateAsync_WhenAmbiguousCommandQuestionAnsweredWithContinuation_ExecutesTheOriginalCommand()
    {
        var (result, telemetry, router, _, _, _) = await RunAmbiguousCommandTurnAsync(
            "ja",
            router =>
            {
                router
                    .Setup(r => r.TryHandleAsync(
                        CommandId.From(GlobalCommandIds.Next),
                        It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync((VoiceCommandDialogResult?)null);
            });

        Assert.True(result.HasFinalResult);
        Assert.True(result.FinalResult!.ShouldContinue);
        router.Verify(
            r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        telemetry.Verify(
            t => t.TrackAmbiguityResolved(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                "accepted",
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Once);
    }

    // Ohne Aktivierungswort wird „hilfe“ in dieser Bestätigungsfrage nicht ausgeführt und als Erkennungsfehler erfasst.
    [Fact]
    public async Task OrchestrateAsync_WhenAmbiguousCommandQuestionAnsweredWithBareHelp_StaysOnTheFailurePath()
    {
        var (result, telemetry, router, _, _, _) = await RunAmbiguousCommandTurnAsync(
            "hilfe",
            _ => { });

        Assert.True(result.HasFinalResult);
        Assert.True(result.FinalResult!.ShouldContinue);
        router.VerifyNoOtherCalls();
        telemetry.Verify(
            t => t.TrackGlobalCommand(It.IsAny<EvaluationSession>(), It.IsAny<string>()),
            Times.Never);
        telemetry.Verify(
            t => t.TrackCommandRecognitionFailure(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Once);
    }

    private static async Task<(
        FormVoiceCommandFieldOrchestrationResult Result,
        Mock<IEvaluationTelemetry> Telemetry,
        Mock<IFormVoiceCommandGlobalCommandRouter> Router,
        List<string> ConfirmationPrompts,
        FormVoiceCommandStateTracker StateTracker,
        Mock<IFormVoiceCommandPromptService> HelpPromptService)> RunAmbiguousCommandTurnAsync(
        string answer,
        Action<Mock<IFormVoiceCommandGlobalCommandRouter>> setupRouter)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var confirmationPrompts = new List<string>();
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                // Der Befehl mit Aktivierungswort liegt mit 70 Prozent Konfidenz im Bereich für eine Bestätigungsfrage.
                return Task.FromResult(new SpeechCaptureResult("befehl weiter", 70));
            });
        speechService
            .Setup(s => s.CaptureConfirmationTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>((prompt, _, _, onStartListening, _, _, _) =>
            {
                confirmationPrompts.Add(prompt);
                onStartListening();
                return Task.FromResult(new SpeechCaptureResult(answer, 90));
            });

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        setupRouter(router);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var helpPromptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict);
        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-ambiguous-command", helpPromptService: helpPromptService.Object);

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Voice);

        return (result, telemetry, router, confirmationPrompts, turn.StateTracker, helpPromptService);
    }
}
