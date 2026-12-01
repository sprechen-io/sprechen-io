using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantWorkflowSettingsRunner
{
    private static readonly TimeSpan WorkflowWatchdog = TimeSpan.FromSeconds(10);

    internal static async Task RunAsync(
        IDialogHost<SpeechAssistantEvent> host,
        UserLanguageState languageState,
        IUserLanguageSettingsWorkflow workflow,
        IVoiceCommandDialog voiceCommand,
        VoiceCommandDialogResult result,
        TaskCompletionSource resumedDialogCalled)
    {
        var messageBus = new SynchronousClientMessageBus();
        using var failures = messageBus.Subscribe<SpeechCaptureFailed>(failure =>
        {
            resumedDialogCalled.TrySetException(new InvalidOperationException($"{failure.ErrorCode}: {failure.Message}"));
            return ValueTask.CompletedTask;
        });
        var fixture = new SpeechAssistantWorkflowFixture
        {
            LanguageState = languageState,
            LanguageSettings = workflow,
            VoiceCommand = voiceCommand,
            Signals = messageBus.Signals
        };
        var context = fixture.CreateContextWithoutSpeechInput();
        var initialState = SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Engaged,
            ActiveDialog = SpeechAssistantDialogKind.VoiceCommand,
            SelectedIsoCode = "de",
            SelectedApplicationId = "test-app",
            SelectedFormId = "test-form"
        };
        var flow = SpeechAssistantWorkflowFixture.CreateFlow(
            context,
            initialState,
            error => resumedDialogCalled.TrySetException(error));
        await host.StartAsync(flow, CancellationToken.None);

        await host.DispatchToActiveAsync(
            new SpeechAssistantVoiceCommandCompletedEvent(result),
            DispatchMode.Enqueue,
            CancellationToken.None);

        await resumedDialogCalled.Task.WaitAsync(WorkflowWatchdog);
    }
}
