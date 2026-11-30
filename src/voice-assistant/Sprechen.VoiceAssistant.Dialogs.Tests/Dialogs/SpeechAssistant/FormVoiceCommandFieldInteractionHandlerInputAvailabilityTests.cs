using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.TestDoubles;
using System.Collections.Immutable;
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
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var router = new FormVoiceCommandGlobalCommandRouter(
            [new FormVoiceCommandInputModeHandler(telemetry.Object, speechService.Object)]);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router);

        var contract = CreateMinimalContract();
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        Assert.True(await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Keyboard));

        var context = CreateContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(
            context, telemetry.Object, session, interpreter, Mock.Of<IFormVoiceCommandPromptService>());

        var result = await turn.RunAsync(handler);

        Assert.True(result.ShouldContinue);
        Assert.NotNull(interpreter.MutableState.FocusedFieldId);
        Assert.Equal(InputMode.Voice, (await interpreter.GetFocusedFieldAsync()).InputMode);
    }

    [Fact]
    public async Task HandleAsync_WhenKeyboardModeActive_BlocksVoiceValueCapture()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();

        SetupFieldEntryTelemetry(telemetry, session);
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Keyboard, false, It.IsAny<int?>()));
        telemetry.Setup(t => t.TrackConstraintViolation(session, "name", "keyboard_mode_active", "warning", TelemetryErrorTriggers.UserInput));
        telemetry.Setup(t => t.TrackRepairAttempt(session, "name", "keyboard_mode_active"));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        SetupValueCapture(speechService, "Max");
        speechService
            .Setup(s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt("de", null),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var router = CreateSubmitRouter();

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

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

        SetupFieldEntryTelemetry(telemetry, session);
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Voice, false, It.IsAny<int?>()));
        telemetry.Setup(t => t.TrackConstraintViolation(session, "name", "voice_input_forbidden", "warning", TelemetryErrorTriggers.UserInput));
        telemetry.Setup(t => t.TrackRepairAttempt(session, "name", "voice_input_forbidden"));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        SetupValueCapture(speechService, "Max");
        speechService
            .Setup(s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetSilentInputOfferPrompt("de", "die Tastatur"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        speechService
            .Setup(s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt("de", "die Tastatur"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var router = CreateSubmitRouter();

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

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
}
