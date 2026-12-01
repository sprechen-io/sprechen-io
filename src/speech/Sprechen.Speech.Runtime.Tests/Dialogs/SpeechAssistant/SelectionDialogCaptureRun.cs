namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class SelectionDialogCaptureRun : IAsyncDisposable
{
    private readonly SpeechRecognitionWorker _worker;

    internal SelectionDialogCaptureRun()
    {
        _worker = Capture.CreateWorker();
    }

    internal SelectionDialogRuntimeTestCapture Capture { get; } = new();

    internal RecordingTextToSpeechPlayer TextToSpeech { get; } = new();

    internal SelectionDialogSpeechTurnRunner CreateTurnRunner()
        => Capture.CreateTurnRunner(_worker, TextToSpeech);

    public ValueTask DisposeAsync() => _worker.DisposeAsync();
}
