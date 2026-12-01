using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class SelectionDialogCaptureFailure(SelectionDialogSpeechFixture<ScriptedSpeechInputClient> speech)
{
    internal RecordingSpeechAssistantTrace Trace { get; } = new();

    internal static VoiceDialogSettings CreateNoRetrySettings()
        => new()
        {
            ConfirmationPolicy = ConfirmationPolicy.Never,
            MaxRetries = 0
        };

    internal ValueTask EnqueueInterruptionAsync(string message = "Synthetic capture interruption.")
        => speech.SpeechClient.Script.EnqueueRecordStepAsync(
            _ => Task.FromException<CapturedSpeechAudio>(new OperationCanceledException(message)));

    internal void AssertTerminalPromptAfterFirstCapture()
    {
        Assert.Equal(1, speech.SpeechClient.RecordCallCount);
        SelectionDialogEvidence.AssertCancelledPrompt(Trace, speech.Tts, "Aufnahmefehler");
    }
}
