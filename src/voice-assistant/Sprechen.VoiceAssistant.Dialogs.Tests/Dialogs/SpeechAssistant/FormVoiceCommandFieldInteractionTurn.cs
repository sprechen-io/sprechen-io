using System.Collections.Immutable;
using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandFieldInteractionTurn
{
    private readonly FormVoiceCommandContext context;
    private readonly EvaluationSession session;
    private readonly FormVoiceCommandStateTracker stateTracker;
    private readonly FormVoiceCommandAutoHelpTracker autoHelp;

    internal IFormDialogRuntime Interpreter { get; }

    internal FormVoiceCommandFieldInteractionTurn(
        FormVoiceCommandContext context,
        IEvaluationTelemetry telemetry,
        EvaluationSession session)
        : this(
            context,
            telemetry,
            session,
            CreateInterpreter(context.Contract),
            new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict).Object)
    {
    }

    internal FormVoiceCommandFieldInteractionTurn(
        FormVoiceCommandContext context,
        IEvaluationTelemetry telemetry,
        EvaluationSession session,
        IFormDialogRuntime interpreter,
        IFormVoiceCommandPromptService promptService)
    {
        this.context = context;
        this.session = session;
        Interpreter = interpreter;
        stateTracker = new FormVoiceCommandStateTracker(telemetry, session);
        autoHelp = new FormVoiceCommandAutoHelpTracker(
            context.VoiceSettings, promptService, stateTracker, interpreter, context.IsoCode);
    }

    internal static FormVoiceCommandFieldInteractionTurn CreateForContract(
        FormContract contract,
        IEvaluationTelemetry telemetry,
        EvaluationSession session)
        => new(FormVoiceCommandFieldInteractionFixture.CreateContext(contract), telemetry, session);

    internal static FormInterpreterRuntimeOwner CreateInterpreter(FormContract contract)
        => new(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

    internal async Task AssertSubmittedNameAsync(FormVoiceCommandFieldHandlingResult result, string expectedName)
    {
        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        Assert.Equal(expectedName, (await Interpreter.GetValuesSnapshotAsync())["name"]);
    }

    internal async Task<FormVoiceCommandFieldHandlingResult> RunAsync(
        FormVoiceCommandFieldInteractionHandler handler)
        => await RunAsync(handler, await Interpreter.GetFocusedFieldAsync());

    internal Task<FormVoiceCommandFieldHandlingResult> RunAsync(
        FormVoiceCommandFieldInteractionHandler handler,
        FormFieldSnapshot field)
        => handler.HandleAsync(
            FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
                context, Interpreter, field, session, stateTracker, autoHelp),
            CancellationToken.None);
}
