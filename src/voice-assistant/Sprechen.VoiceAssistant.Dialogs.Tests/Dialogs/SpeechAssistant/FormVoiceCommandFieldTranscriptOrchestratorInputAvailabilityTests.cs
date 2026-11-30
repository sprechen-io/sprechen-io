using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptOrchestratorTestFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestCapture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestField;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldTranscriptOrchestratorCaptureTests))]
public sealed class FormVoiceCommandFieldTranscriptOrchestratorInputAvailabilityTests
{
    // Im Tastaturmodus bleibt die Aufnahme von Feldwerten gesperrt. Stattdessen wird eine einzelne Befehlsaufnahme mit dem Ablehnungshinweis angefordert.
    [Fact]
    public async Task OrchestrateAsync_WhenKeyboardModeActive_CompletesWithoutInvokingCapture()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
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
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("Max", null));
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
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("Max", null));
            });

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var contract = CreateMinimalContract();
        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-keyboard-precapture", contract);

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Keyboard);

        Assert.True(result.HasFinalResult);
        speechService.Verify(
            s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        speechService.Verify(
            s => s.CaptureConfirmationTranscriptAsync(
                FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt(
                    contract,
                    "de",
                    PolitenessLevel.Formal,
                    silentInputFallback: null),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // Bei gesperrter Spracheingabe wird für das einzige Feld der Ablehnungshinweis angefordert.
    // Eine anschließende Befehlsaufnahme hält die Navigation erreichbar, ohne einen Feldwert aufzunehmen.
    [Fact]
    public async Task OrchestrateAsync_WhenVoiceInputForbiddenByPrivacyPolicy_CompletesWithoutInvokingCapture()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        speechService
            .Setup(s => s.CaptureConfirmationTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("Max", null));
            });

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var contract = CreateMinimalContract(
            privacyClass: PrivacyClass.Secret,
            sensitiveDataPolicy: new SensitiveDataPolicy
            {
                VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputForbidden,
                SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard
            });
        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-forbidden-precapture", contract);

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Voice);

        Assert.True(result.HasFinalResult);
        speechService.Verify(
            s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        speechService.Verify(
            s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt(
                    contract,
                    "de",
                    PolitenessLevel.Formal,
                    "die Tastatur"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        // Die Befehlsaufnahme beginnt mit einem neutralen Hinweis, bevor überhaupt eine Antwort vorliegt.
        speechService.Verify(
            s => s.CaptureConfirmationTranscriptAsync(
                FormInputFeedbackPromptBuilder.GetCommandParkWaitingPrompt(
                    contract,
                    "de",
                    PolitenessLevel.Formal),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // Der Befehl zum Wechsel zur Spracheingabe wird auch nach der Tastatureingabe-Sperre an den Router weitergegeben.
    [Fact]
    public async Task OrchestrateAsync_WhenKeyboardModeActive_ParkTurnExecutesModeCommand()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.CaptureConfirmationTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("befehl spracheingabe", null));
            });

        var expectedDialogResult = VoiceCommandDialogResult.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.InputModeVoice),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDialogResult);

        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-keyboard-park-command");

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Keyboard);

        Assert.True(result.HasFinalResult);
        Assert.Same(expectedDialogResult, result.FinalResult!.DialogResult);
        router.VerifyAll();
        speechService.Verify(
            s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // Eine ausbleibende Antwort auf die Befehlsaufnahme beendet diesen Dialogschritt ohne weitere Rückfrage.
    [Fact]
    public async Task OrchestrateAsync_WhenKeyboardModeActiveAndParkTurnSilent_AdvancesFocusWithoutReasking()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.CaptureConfirmationTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NoSpeechDetectedException());

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-keyboard-park-silence");

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Keyboard);

        // Der Vertrag enthält kein Folgefeld; geprüft wird die Fortsetzung nach genau einer Befehlsaufnahme.
        Assert.True(result.HasFinalResult);
        Assert.True(result.FinalResult!.ShouldContinue);
        router.VerifyNoOtherCalls();
        speechService.Verify(
            s => s.CaptureConfirmationTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
