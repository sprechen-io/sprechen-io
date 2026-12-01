using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandInputModeHandlerFixture
{
    internal FormVoiceCommandInputModeHandlerFixture(
        MockBehavior telemetryBehavior = MockBehavior.Strict,
        MockBehavior speechBehavior = MockBehavior.Strict)
    {
        Telemetry = new Mock<IEvaluationTelemetry>(telemetryBehavior);
        SpeechService = new Mock<IFormVoiceCommandSpeechService>(speechBehavior);
        Handler = new FormVoiceCommandInputModeHandler(Telemetry.Object, SpeechService.Object);
    }

    internal Mock<IEvaluationTelemetry> Telemetry { get; }

    internal Mock<IFormVoiceCommandSpeechService> SpeechService { get; }

    internal FormVoiceCommandInputModeHandler Handler { get; }

    internal static FormVoiceCommandInputModeHandlerFixture ForModeChange(
        string fromMode, string toMode, string expectedFeedback)
    {
        var fixture = new FormVoiceCommandInputModeHandlerFixture();
        fixture.Telemetry
            .Setup(t => t.TrackInputModeChanged(
                It.IsAny<EvaluationSession>(),
                "name",
                fromMode,
                toMode,
                TelemetryInputModeTriggers.ExplicitCommand));
        fixture.SpeechService.ExpectFeedback("de", expectedFeedback);
        return fixture;
    }

    internal void VerifyModeChange()
    {
        SpeechService.VerifyAll();
        Telemetry.VerifyAll();
    }

    internal FormVoiceCommandGlobalCommandContext CreateContext(
        string commandId,
        string valueTypeJson = """{"kind":"string"}""",
        PrivacyClass? privacyClass = null,
        SensitiveDataPolicy? sensitiveDataPolicy = null)
    {
        var selection = FormVoiceCommandTestForm.CreateSelection(valueTypeJson, privacyClass, sensitiveDataPolicy);
        var interpreter = new FormInterpreterRuntimeOwner(
            selection.Contract, requestedIsoCode: "de", ImmutableDictionary<string, string>.Empty);

        return new FormVoiceCommandGlobalCommandContext(
            Request: new FormVoiceCommandGlobalCommandRequest(
                CommandId: commandId,
                IsoCode: "de",
                Argument: null),
            Selection: selection,
            Runtime: new FormVoiceCommandGlobalCommandRuntime(
                Interpreter: interpreter,
                Session: new EvaluationSession("session", EvaluationChannel.Voice, "test-app", "form-1"),
                StateTracker: new TestFormVoiceCommandDialogStateTracker()));
    }
}
