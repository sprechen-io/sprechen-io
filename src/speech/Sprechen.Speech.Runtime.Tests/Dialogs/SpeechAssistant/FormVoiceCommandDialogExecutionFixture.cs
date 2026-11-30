using System.Collections.Immutable;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogExecutionFixture
{
    internal static async Task<VoiceCommandDialogResult> RunDialogWithTimeoutAsync(
        FormVoiceCommandDialog dialog,
        FormContract contract,
        RecordingTextToSpeechPlayer tts,
        Func<string, string> timeoutMessage)
    {
        var executionTask = dialog.ExecuteAsync(
            "de",
            contract.ApplicationId,
            formId: contract.FormId,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", tts.Calls.Select(call => call.Text));
            throw new Xunit.Sdk.XunitException(timeoutMessage(prompts));
        }

        return await executionTask;
    }
}
