using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogExecutionFixture
{
    internal static async Task<VoiceCommandDialogResult> RunDialogWithTimeoutAsync(
        FormVoiceCommandDialog dialog,
        FormContract contract,
        RecordingTextToSpeechPlayer tts,
        Func<string, string> timeoutMessage)
        => await RunDialogWithTimeoutAsync(dialog, contract.ApplicationId, contract.FormId, tts, timeoutMessage);

    internal static async Task<VoiceCommandDialogResult> RunDialogWithTimeoutAsync(
        FormVoiceCommandDialog dialog,
        string applicationId,
        string? formId,
        RecordingTextToSpeechPlayer tts,
        Func<string, string> timeoutMessage)
    {
        var executionTask = ExecuteEmptySessionAsync(dialog, "de", applicationId, formId);

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", tts.Calls.Select(call => call.Text));
            throw new Xunit.Sdk.XunitException(timeoutMessage(prompts));
        }

        return await executionTask;
    }
}
