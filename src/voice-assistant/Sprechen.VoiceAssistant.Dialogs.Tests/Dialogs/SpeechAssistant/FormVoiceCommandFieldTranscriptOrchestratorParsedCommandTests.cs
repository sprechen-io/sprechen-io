using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptOrchestratorTestFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestField;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestCapture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldTranscriptOrchestratorCaptureTests))]
public sealed class FormVoiceCommandFieldTranscriptOrchestratorParsedCommandTests
{
    [Fact]
    public async Task OrchestrateAsync_WhenCommandPrefixAndKnownCommand_ReturnsCommandResult()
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
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("kommando weiter", null));
            });

        var expectedDialogResult = VoiceCommandDialogResult.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDialogResult);

        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-2");
        var session = turn.Session;
        var field = turn.Field;

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Voice);

        Assert.True(result.HasFinalResult);
        Assert.Same(expectedDialogResult, result.FinalResult!.DialogResult);
        telemetry.Verify(t => t.TrackGlobalCommand(session, GlobalCommandIds.Next), Times.Once);
        telemetry.Verify(t => t.TrackAmbiguityResolved(
            session,
            "input_vs_command",
            "context_default",
            CommandSignalClass.Clear,
            "accepted",
            field.FieldId,
            GlobalCommandIds.Next), Times.Once);
        router.VerifyAll();
    }

    [Fact]
    public async Task OrchestrateAsync_WhenFormerInputPrefixWordIsSpoken_ReturnsTranscriptForApplyVerbatim()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateSpeechServiceWithFieldTranscript("eingabe max mustermann");

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-3");

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Voice);

        Assert.False(result.HasFinalResult);
        Assert.Equal("eingabe max mustermann", result.RequiredTranscriptForApply);
        Assert.NotNull(result.AmbiguityTelemetry);
        Assert.Equal(CommandSignalClass.NoCommand, result.AmbiguityTelemetry.Value.CommandSignalClass);
        Assert.Equal("context_default", result.AmbiguityTelemetry.Value.ResolutionStrategy);
        router.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OrchestrateAsync_WhenEditValueCommandIsCaptured_UsesTheCorrectionPath()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = CreateSpeechServiceWithFieldTranscript("korrigieren");
        speechService
            .Setup(s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetCorrectionRequestedPrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-edit");

        telemetry.Setup(t => t.TrackStateEntry(turn.Session, DialogStates.Prompting));
        telemetry.Setup(t => t.TrackStateEntry(turn.Session, DialogStates.Listening));
        telemetry.Setup(t => t.TrackStateEntry(turn.Session, DialogStates.Interpreting));
        telemetry.Setup(t => t.TrackRepairAttempt(turn.Session, turn.Field.FieldId, FormVoiceCommandFieldErrorCodes.ManualCorrection));
        telemetry.Setup(t => t.TrackStateEntry(turn.Session, DialogStates.Prompting));

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Voice);

        Assert.True(result.HasFinalResult);
        Assert.True(result.FinalResult!.ShouldContinue);
        Assert.Equal(DialogMicroStateIds.Prompting, turn.StateTracker.CurrentMicroState);
        telemetry.VerifyAll();
        router.VerifyNoOtherCalls();
        speechService.VerifyAll();
    }

    [Fact]
    public async Task OrchestrateAsync_WhenRepeatIsEmbeddedInFlowingText_ClassifiesAsNoCommand()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateSpeechServiceWithFieldTranscript("meine adresse ist wiederholen strasse 1");

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-4");

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Voice);

        Assert.False(result.HasFinalResult);
        Assert.Equal("meine adresse ist wiederholen strasse 1", result.RequiredTranscriptForApply);
        Assert.NotNull(result.AmbiguityTelemetry);
        Assert.Equal(CommandSignalClass.NoCommand, result.AmbiguityTelemetry.Value.CommandSignalClass);
        Assert.Equal("context_default", result.AmbiguityTelemetry.Value.ResolutionStrategy);
        Assert.Null(result.AmbiguityTelemetry.Value.CommandId);

        router.VerifyNoOtherCalls();
    }
}
