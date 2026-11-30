using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptOrchestratorTestFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestCapture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestField;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;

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
        // Der Befehl mit Aktivierungswort liegt mit 70 Prozent Konfidenz im Bereich für eine Bestätigungsfrage.
        SetupValueCapture(speechService, "befehl weiter", confidence: 70);
        SetupCommandCapture(speechService, answer, confidence: 90, observePrompt: confirmationPrompts.Add);

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        setupRouter(router);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var helpPromptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict);
        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-ambiguous-command", helpPromptService: helpPromptService.Object);

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Voice);

        return (result, telemetry, router, confirmationPrompts, turn.StateTracker, helpPromptService);
    }
}
