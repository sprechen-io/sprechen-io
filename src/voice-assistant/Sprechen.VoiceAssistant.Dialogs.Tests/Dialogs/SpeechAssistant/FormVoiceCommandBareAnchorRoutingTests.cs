using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Behandlung eines alleinstehenden Aktivierungsworts im Wertefeld.
/// Der Zweig soll eine erneute Eingabe ermöglichen, eine Rückmeldung anfordern
/// und keinen Text zur Feldübernahme weitergeben.
/// </summary>
public sealed class FormVoiceCommandBareAnchorRoutingTests
{
    [Theory]
    [InlineData("okay guide")]
    [InlineData("okayguide")]
    public async Task ResolveAsync_ForBareCommandAnchor_StaysFieldLocal_ReprompsNeverCommitsNeverAborts(string transcript)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);

        var branch = new FormVoiceCommandAmbiguityTranscriptBranch(
            new FormVoiceCommandAmbiguityResolver(),
            new FormVoiceCommandFieldErrorHandlingService(telemetry.Object, speechService.Object, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy()),
            new FormVoiceCommandInputVsCommandTelemetry(
                telemetry.Object,
                new InputVsCommandResolutionStrategyMapper()));

        var turnContext = BareAnchorFieldTurnScenario.CreateTurnContext(telemetry.Object, anchorForms: ["okay guide"]);

        var result = await branch.ResolveAsync(
            turnContext,
            CreateInterpretation(transcript),
            sttConfidencePercent: 95,
            CancellationToken.None);

        Assert.True(result.HasFinalResult);

        var handling = result.FinalResult!;
        Assert.True(handling.ShouldContinue);
        Assert.False(handling.WasSubmitted);
        Assert.Null(handling.DialogResult);

        // Keinen Text zur Feldübernahme und keinen Annahmekontext weitergeben.
        Assert.Null(result.TranscriptForApply);
        Assert.Null(result.AmbiguityTelemetry);

        // Fehlgeschlagene Eingabe protokollieren und eine Rückmeldung anfordern.
        telemetry.Verify(
            t => t.TrackConstraintViolation(
                turnContext.Session,
                turnContext.Field.FieldId,
                FormVoiceCommandFieldErrorCodes.UnrecognizedInput,
                SeverityLevels.Warning,
                TelemetryErrorTriggers.SystemRecognition),
            Times.Once);
        speechService.Verify(
            s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()),
            Times.Once);

        router.VerifyNoOtherCalls();
    }

    private static FormVoiceCommandTranscriptInterpretation CreateInterpretation(string transcript)
        => new(
            new FormVoiceCommandTranscriptSource(
                TrimmedTranscript: transcript,
                InputTranscript: transcript,
                HasExplicitCommandPrefix: false),
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: false,
                ParsedCommandId: string.Empty,
                ParsedCommandArgument: null,
                CommandSignalClass: CommandSignalClass.NoCommand),
            new FormVoiceCommandInterpretationMode(
                IsTextField: true,
                IsLiteralMode: false,
                IsDigitsMode: false,
                ShouldExecuteParsedCommand: false,
                ShouldExecuteParsedCommandInDigitsMode: false));
}
