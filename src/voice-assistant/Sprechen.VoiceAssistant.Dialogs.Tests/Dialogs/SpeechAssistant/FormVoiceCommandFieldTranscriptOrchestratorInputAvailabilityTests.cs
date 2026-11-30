using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionCommandFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestCapture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestField;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldTranscriptOrchestratorCaptureTests))]
public sealed class FormVoiceCommandFieldTranscriptOrchestratorInputAvailabilityTests
{
    // Im Tastaturmodus bleibt die Aufnahme von Feldwerten gesperrt. Stattdessen wird eine einzelne Befehlsaufnahme mit dem Ablehnungshinweis angefordert.
    [Fact]
    public async Task OrchestrateAsync_WhenKeyboardModeActive_CompletesWithoutInvokingCapture()
    {
        var speechService = CreateSpeechServiceWithFieldTranscript("Max");
        SetupCommandCapture(speechService, "Max");
        var scenario = new FormVoiceCommandFieldTranscriptTestScenario(speechService.Object);

        var contract = CreateMinimalContract();
        var result = await scenario.RunAsync("session-keyboard-precapture", InputMode.Keyboard, contract);

        Assert.True(result.HasFinalResult);
        speechService.VerifyValueCapture(Times.Never());
        VerifyCommandParkPrompt(
            speechService,
            FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt(
                contract,
                "de",
                PolitenessLevel.Formal,
                silentInputFallback: null));
    }

    // Bei gesperrter Spracheingabe wird für das einzige Feld der Ablehnungshinweis angefordert.
    // Eine anschließende Befehlsaufnahme hält die Navigation erreichbar, ohne einen Feldwert aufzunehmen.
    [Fact]
    public async Task OrchestrateAsync_WhenVoiceInputForbiddenByPrivacyPolicy_CompletesWithoutInvokingCapture()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        AllowGermanFeedback(speechService);
        SetupCommandCapture(speechService, "Max");
        var scenario = new FormVoiceCommandFieldTranscriptTestScenario(speechService.Object);

        var contract = CreateMinimalContract(
            privacyClass: PrivacyClass.Secret,
            sensitiveDataPolicy: new SensitiveDataPolicy
            {
                VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputForbidden,
                SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard
            });
        var result = await scenario.RunAsync("session-forbidden-precapture", InputMode.Voice, contract);

        Assert.True(result.HasFinalResult);
        speechService.VerifyValueCapture(Times.Never());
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
        VerifyCommandParkPrompt(
            speechService,
            FormInputFeedbackPromptBuilder.GetCommandParkWaitingPrompt(
                contract,
                "de",
                PolitenessLevel.Formal));
    }

    // Der Befehl zum Wechsel zur Spracheingabe wird auch nach der Tastatureingabe-Sperre an den Router weitergegeben.
    [Fact]
    public async Task OrchestrateAsync_WhenKeyboardModeActive_ParkTurnExecutesModeCommand()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        SetupCommandCapture(speechService, "befehl spracheingabe");
        var scenario = new FormVoiceCommandFieldTranscriptTestScenario(speechService.Object);

        var expectedDialogResult = CreateBackToSelectionResult();
        SetupCommand(scenario.Router, GlobalCommandIds.InputModeVoice, expectedDialogResult);

        var result = await scenario.RunAsync("session-keyboard-park-command", InputMode.Keyboard);

        Assert.True(result.HasFinalResult);
        Assert.Same(expectedDialogResult, result.FinalResult!.DialogResult);
        scenario.Router.VerifyAll();
        speechService.VerifyValueCapture(Times.Never());
    }

    // Eine ausbleibende Antwort auf die Befehlsaufnahme beendet diesen Dialogschritt ohne weitere Rückfrage.
    [Fact]
    public async Task OrchestrateAsync_WhenKeyboardModeActiveAndParkTurnSilent_AdvancesFocusWithoutReasking()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        SetupGermanCommandCapture(speechService).ThrowsAsync(new NoSpeechDetectedException());
        var scenario = new FormVoiceCommandFieldTranscriptTestScenario(speechService.Object);

        var result = await scenario.RunAsync("session-keyboard-park-silence", InputMode.Keyboard);

        // Der Vertrag enthält kein Folgefeld; geprüft wird die Fortsetzung nach genau einer Befehlsaufnahme.
        Assert.True(result.HasFinalResult);
        Assert.True(result.FinalResult!.ShouldContinue);
        scenario.Router.VerifyNoOtherCalls();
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

    private static void VerifyCommandParkPrompt(Mock<IFormVoiceCommandSpeechService> speechService, string prompt)
    {
        speechService.Verify(
            s => s.CaptureConfirmationTranscriptAsync(
                prompt,
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
