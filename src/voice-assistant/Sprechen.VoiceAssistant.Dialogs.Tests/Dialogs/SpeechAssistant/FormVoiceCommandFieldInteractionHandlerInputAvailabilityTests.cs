using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionCommandFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionHandlerFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionTestTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerInputAvailabilityTests
{
    [Fact]
    public async Task HandleAsync_WhenKeyboardModeParkExecutesVoiceCommand_KeepsFocusAndContinues()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var session = CreateTestSession();
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        SetupCommandCapture(speechService, "befehl spracheingabe");
        AllowGermanFeedback(speechService);

        var router = new FormVoiceCommandGlobalCommandRouter(
            [new FormVoiceCommandInputModeHandler(telemetry.Object, speechService.Object)]);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router);

        var contract = CreateMinimalContract();
        var interpreter = FormVoiceCommandFieldInteractionTurn.CreateInterpreter(contract);
        IFormDialogRuntime runtime = interpreter;
        Assert.True(await runtime.TrySetFocusedFieldInputModeAsync(InputModes.Keyboard));

        var context = CreateContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(
            context, telemetry.Object, session, interpreter, Mock.Of<IFormVoiceCommandPromptService>());

        var result = await turn.RunAsync(handler);

        Assert.True(result.ShouldContinue);
        Assert.NotNull(interpreter.MutableState.FocusedFieldId);
        Assert.Equal(InputMode.Voice, (await runtime.GetFocusedFieldAsync()).InputMode);
    }

    [Fact]
    public async Task HandleAsync_WhenKeyboardModeActive_BlocksVoiceValueCapture()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();

        SetupBlockedInputTelemetry(telemetry, session, InputModes.Keyboard, "keyboard_mode_active");

        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        SetupValueCapture(speechService, "Max");
        AllowGermanFeedback(
            speechService, FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt("de", null));

        var handler = CreateHandlerWithSubmitRouter(telemetry, speechService);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);
        var interpreter = turn.Interpreter;
        Assert.True(await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Keyboard));

        var result = await turn.RunAsync(handler);

        Assert.Null(result.DialogResult);
        Assert.False((await interpreter.GetValuesSnapshotAsync()).ContainsKey("name"));
    }

    [Fact]
    public async Task HandleAsync_WhenVoiceInputIsForbiddenByPolicy_PromptsSilentFallback()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();

        SetupBlockedInputTelemetry(telemetry, session, InputModes.Voice, "voice_input_forbidden");

        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        SetupValueCapture(speechService, "Max");
        AllowGermanFeedback(
            speechService, FormInputFeedbackPromptBuilder.GetSilentInputOfferPrompt("de", "die Tastatur"));
        AllowGermanFeedback(
            speechService, FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt("de", "die Tastatur"));

        var handler = CreateHandlerWithSubmitRouter(telemetry, speechService);

        var contract = CreateMinimalContract(
            privacyClass: PrivacyClass.Secret,
            sensitiveDataPolicy: new SensitiveDataPolicy
            {
                SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard
            });
        var context = CreateContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);
        var interpreter = turn.Interpreter;

        var result = await turn.RunAsync(handler);

        Assert.Null(result.DialogResult);
        Assert.False((await interpreter.GetValuesSnapshotAsync()).ContainsKey("name"));
    }

    private static void SetupBlockedInputTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session,
        string inputMode,
        string reason)
    {
        SetupFieldEntryTelemetry(telemetry, session);
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", inputMode, false, It.IsAny<int?>()));
        telemetry.Setup(t => t.TrackConstraintViolation(session, "name", reason, "warning", TelemetryErrorTriggers.UserInput));
        telemetry.Setup(t => t.TrackRepairAttempt(session, "name", reason));
    }

    private static FormVoiceCommandFieldInteractionHandler CreateHandlerWithSubmitRouter(
        Mock<IEvaluationTelemetry> telemetry,
        Mock<IFormVoiceCommandSpeechService> speechService)
    {
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var router = CreateSubmitRouter();
        return CreateFieldInteractionHandler(telemetry.Object, speechService.Object, submissionService.Object, router.Object);
    }
}
