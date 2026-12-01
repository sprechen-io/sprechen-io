using System.Collections.Immutable;
using System.Linq.Expressions;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandCancelTestContext
{
    internal static readonly Expression<Func<IFormVoiceCommandSpeechService, Task<bool?>>> ConfirmInGerman =
        service => service.ConfirmYesNoAsync(
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<string>(),
            "de",
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<CancellationToken>());

    internal static FormVoiceCommandGlobalCommandContext CreateContext(
        string sessionId,
        out List<string> transitions,
        VoiceDialogSettings? voiceSettings = null)
    {
        var selection = FormVoiceCommandTestForm.CreateSelection();
        var interpreter = new FormInterpreterRuntimeOwner(
            selection.Contract, requestedIsoCode: "de", ImmutableDictionary<string, string>.Empty);

        transitions = [];

        return new FormVoiceCommandGlobalCommandContext(
            Request: new FormVoiceCommandGlobalCommandRequest(
                CommandId: GlobalCommandIds.Cancel,
                IsoCode: "de",
                Argument: null),
            Selection: selection with { VoiceSettings = voiceSettings ?? selection.VoiceSettings },
            Runtime: new FormVoiceCommandGlobalCommandRuntime(
                Interpreter: interpreter,
                Session: new EvaluationSession(sessionId, EvaluationChannel.Voice, "test-app", "form-1"),
                StateTracker: new TestFormVoiceCommandDialogStateTracker(transitions)));
    }
}
