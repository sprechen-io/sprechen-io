using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class ParsedCommandBranchTestFixture
{
    internal static (ParsedCommandBranch Branch, FormVoiceCommandFieldTurnContext TurnContext) CreateBranchTurn(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandGlobalCommandRouter router,
        IFormTranscriptParser? yesNoParser = null)
    {
        var errorHandling = new FormVoiceCommandFieldErrorHandlingService(
            telemetry, speechService, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy());
        var branch = new ParsedCommandBranch(
            new FormVoiceCommandGlobalCommandExecutionService(telemetry, router),
            errorHandling,
            new FormVoiceCommandInputVsCommandTelemetry(
                telemetry,
                new InputVsCommandResolutionStrategyMapper()),
            FormVoiceCommandFieldInteractionApplyFactory.CreateConfirmationDecisionService(
                speechService, yesNoParser ?? CreateYesNoParser(parsedValue: false)),
            telemetry);
        return (branch, FormVoiceCommandFieldTranscriptBranchTestTurn.CreateForInterpretation(telemetry));
    }

    internal static void SetupNextCommand(
        Mock<IFormVoiceCommandGlobalCommandRouter> router,
        VoiceCommandDialogResult? result)
    {
        router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }

    internal static IFormTranscriptParser CreateYesNoParser(bool parsedValue)
    {
        var parser = new Mock<IFormTranscriptParser>(MockBehavior.Loose);
        parser
            .Setup(p => p.ParseYesNo(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(FormTranscriptParseOutcome.Succeeded(parsedValue ? "true" : "false"));
        return parser.Object;
    }

    internal static FormVoiceCommandTranscriptInterpretation CreateNextInterpretation(
        bool isLiteralMode,
        bool shouldExecuteParsedCommand)
        => CreateTextFieldInterpretation(
            "weiter",
            hasExplicitCommandPrefix: false,
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: true,
                ParsedCommandId: GlobalCommandIds.Next,
                ParsedCommandArgument: null,
                CommandSignalClass: CommandSignalClass.Clear),
            isLiteralMode,
            shouldExecuteParsedCommand);

    internal static FormVoiceCommandTranscriptInterpretation CreateNoCommandInterpretation(
        string transcript,
        bool hasExplicitCommandPrefix)
        => CreateTextFieldInterpretation(
            transcript,
            hasExplicitCommandPrefix,
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: false,
                ParsedCommandId: string.Empty,
                ParsedCommandArgument: null,
                CommandSignalClass: CommandSignalClass.NoCommand),
            isLiteralMode: false,
            shouldExecuteParsedCommand: false);

    private static FormVoiceCommandTranscriptInterpretation CreateTextFieldInterpretation(
        string transcript,
        bool hasExplicitCommandPrefix,
        FormVoiceCommandParsedCommand parsedCommand,
        bool isLiteralMode,
        bool shouldExecuteParsedCommand)
        => new(
            new FormVoiceCommandTranscriptSource(
                TrimmedTranscript: transcript,
                InputTranscript: transcript,
                HasExplicitCommandPrefix: hasExplicitCommandPrefix),
            parsedCommand,
            new FormVoiceCommandInterpretationMode(
                IsTextField: true,
                IsLiteralMode: isLiteralMode,
                IsDigitsMode: false,
                ShouldExecuteParsedCommand: shouldExecuteParsedCommand,
                ShouldExecuteParsedCommandInDigitsMode: false));
}
