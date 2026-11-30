using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionHandlerFactory;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class DeniedGuidedEntryFixture
{
    private readonly Mock<IFormVoiceCommandSpeechService> speechService;
    private readonly FormVoiceCommandFieldInteractionHandler handler;
    private readonly FormVoiceCommandFieldInteractionTurn turn;

    internal List<(string Kind, string Text)> Output { get; } = [];

    internal DeniedGuidedEntryFixture(FormInterpreterRuntimeOwner interpreter)
    {
        speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.Setup(x => x.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, VoiceDialogSettings, CancellationToken>((text, _, _, _) => Output.Add(("announcement", text)))
            .Returns(Task.CompletedTask);
        speechService.Setup(x => x.CaptureConfirmationTranscriptAsync(It.IsAny<string>(), "de", It.IsAny<FormVoiceCommandCaptureSettings>(), It.IsAny<Action>(), It.IsAny<SpeechCaptureTelemetryContext?>(), It.IsAny<SpeechKeyterms?>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>((prompt, _, _, onStartListening, _, _, _) =>
            {
                Output.Add(("command-capture", prompt));
                onStartListening();
                return Task.FromResult(new SpeechCaptureResult(null, null));
            });
        var telemetry = Mock.Of<IEvaluationTelemetry>();
        handler = CreateFieldInteractionHandler(telemetry, speechService.Object, Mock.Of<IFormVoiceCommandSubmissionService>(), Mock.Of<IFormVoiceCommandGlobalCommandRouter>());
        var session = new EvaluationSession("denied-guidance", EvaluationChannel.Voice, "app", "current");
        turn = new FormVoiceCommandFieldInteractionTurn(
            CreateContext(interpreter.Contract),
            telemetry,
            session,
            interpreter,
            Mock.Of<IFormVoiceCommandPromptService>());
    }

    internal static FormInterpreterRuntimeOwner CreateInterpreter(bool keyboardMode, bool canMoveNext)
    {
        var contract = canMoveNext ? CreateTwoGuidedGroupsContract() : CreateGuidedNamePairContract();
        if (!keyboardMode)
        {
            var variable = contract.Variables.Single(v => v.VariableId.Value == "name");
            variable.PrivacyClass = PrivacyClass.Secret;
            variable.SensitiveDataPolicy = new SensitiveDataPolicy { SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard };
        }
        return new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
    }

    internal Task RunAsync() => turn.RunAsync(handler);

    internal void VerifyNoValueCapture()
    {
        speechService.Verify(x => x.CaptureTranscriptAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<FormVoiceCommandCaptureSettings>(), It.IsAny<Action>(), It.IsAny<SpeechCaptureTelemetryContext?>(), It.IsAny<RecognitionProfile>(), It.IsAny<SpeechKeyterms?>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
