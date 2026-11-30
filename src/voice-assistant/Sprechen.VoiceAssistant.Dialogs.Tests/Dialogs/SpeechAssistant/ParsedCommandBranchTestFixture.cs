using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class ParsedCommandBranchTestFixture
{
    internal static ParsedCommandBranch CreateBranch(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandGlobalCommandRouter router,
        IFormTranscriptParser? yesNoParser = null)
    {
        var errorHandling = new FormVoiceCommandFieldErrorHandlingService(
            telemetry, speechService, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy());
        return new ParsedCommandBranch(
            new FormVoiceCommandGlobalCommandExecutionService(telemetry, router),
            errorHandling,
            new FormVoiceCommandInputVsCommandTelemetry(
                telemetry,
                new InputVsCommandResolutionStrategyMapper()),
            FormVoiceCommandFieldInteractionApplyFactory.CreateConfirmationDecisionService(
                speechService, yesNoParser ?? CreateYesNoParser(parsedValue: false)),
            telemetry);
    }

    internal static IFormTranscriptParser CreateYesNoParser(bool parsedValue)
    {
        var parser = new Mock<IFormTranscriptParser>(MockBehavior.Loose);
        parser
            .Setup(p => p.ParseYesNo(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(FormTranscriptParseOutcome.Succeeded(parsedValue ? "true" : "false"));
        return parser.Object;
    }

    internal static FormVoiceCommandTranscriptInterpretation CreateExecutableCommandInterpretation()
    {
        return new FormVoiceCommandTranscriptInterpretation(
            new FormVoiceCommandTranscriptSource(
                TrimmedTranscript: "weiter",
                InputTranscript: "weiter",
                HasExplicitCommandPrefix: false),
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: true,
                ParsedCommandId: GlobalCommandIds.Next,
                ParsedCommandArgument: null,
                CommandSignalClass: CommandSignalClass.Clear),
            new FormVoiceCommandInterpretationMode(
                IsTextField: true,
                IsLiteralMode: false,
                IsDigitsMode: false,
                ShouldExecuteParsedCommand: true,
                ShouldExecuteParsedCommandInDigitsMode: false));
    }

    internal static FormVoiceCommandTranscriptInterpretation CreateUnknownCommandInterpretation()
    {
        return new FormVoiceCommandTranscriptInterpretation(
            new FormVoiceCommandTranscriptSource(
                TrimmedTranscript: "befehl wolkenkratzer",
                InputTranscript: "befehl wolkenkratzer",
                HasExplicitCommandPrefix: true),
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

    internal static FormVoiceCommandTranscriptInterpretation CreateLiteralNextInterpretation()
    {
        return new FormVoiceCommandTranscriptInterpretation(
            new FormVoiceCommandTranscriptSource(
                TrimmedTranscript: "weiter",
                InputTranscript: "weiter",
                HasExplicitCommandPrefix: false),
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: true,
                ParsedCommandId: GlobalCommandIds.Next,
                ParsedCommandArgument: null,
                CommandSignalClass: CommandSignalClass.Clear),
            new FormVoiceCommandInterpretationMode(
                IsTextField: true,
                IsLiteralMode: true,
                IsDigitsMode: false,
                ShouldExecuteParsedCommand: false,
                ShouldExecuteParsedCommandInDigitsMode: false));
    }
}
