using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionCommandFixture;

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

    internal static FormContract CreateGermanCommandContract()
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true
        };

    internal static void SetupNextCommand(
        Mock<IFormVoiceCommandGlobalCommandRouter> router,
        VoiceCommandDialogResult? result)
        => SetupCommand(router, GlobalCommandIds.Next, result);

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
        bool shouldExecuteParsedCommand,
        string transcript = "weiter")
        => CreateClearCommandInterpretation(
            GlobalCommandIds.Next, transcript, shouldExecuteParsedCommand, isLiteralMode);

    internal static FormVoiceCommandTranscriptInterpretation CreateClearCommandInterpretation(
        string commandId,
        string transcript,
        bool shouldExecuteParsedCommand,
        bool isLiteralMode = false,
        bool isTextField = true)
        => CreateInterpretation(
            transcript,
            hasExplicitCommandPrefix: false,
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: true,
                ParsedCommandId: commandId,
                ParsedCommandArgument: null,
                CommandSignalClass: CommandSignalClass.Clear),
            isTextField,
            isLiteralMode,
            shouldExecuteParsedCommand);

    internal static FormVoiceCommandTranscriptInterpretation CreateNoCommandInterpretation(
        string transcript,
        bool hasExplicitCommandPrefix)
        => CreateInterpretation(
            transcript,
            hasExplicitCommandPrefix,
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: false,
                ParsedCommandId: string.Empty,
                ParsedCommandArgument: null,
                CommandSignalClass: CommandSignalClass.NoCommand),
            isTextField: true,
            isLiteralMode: false,
            shouldExecuteParsedCommand: false);

    private static FormVoiceCommandTranscriptInterpretation CreateInterpretation(
        string transcript,
        bool hasExplicitCommandPrefix,
        FormVoiceCommandParsedCommand parsedCommand,
        bool isTextField,
        bool isLiteralMode,
        bool shouldExecuteParsedCommand)
        => new(
            new FormVoiceCommandTranscriptSource(
                TrimmedTranscript: transcript,
                InputTranscript: transcript,
                HasExplicitCommandPrefix: hasExplicitCommandPrefix),
            parsedCommand,
            new FormVoiceCommandInterpretationMode(
                IsTextField: isTextField,
                IsLiteralMode: isLiteralMode,
                IsDigitsMode: false,
                ShouldExecuteParsedCommand: shouldExecuteParsedCommand,
                ShouldExecuteParsedCommandInDigitsMode: false));
}
