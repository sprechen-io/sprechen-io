namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormsCatalogLanguageChangeTestInput
{
    internal static ValueTask EnqueueTranscriptAsync(
        ScriptedSpeechInputClient speechClient,
        string transcript)
    {
        speechClient.Script.EnqueueTranscript(transcript, confidencePercent: 95);
        return speechClient.Script.EnqueueRecordStepAsync(
            _ => Task.FromResult(new CapturedSpeechAudio(
                SpeechAudioMimeType.Pcm,
                [Array.Empty<byte>()])));
    }

    internal static ValueTask EnqueueSilenceAsync(ScriptedSpeechInputClient speechClient)
        => speechClient.Script.EnqueueRecordStepAsync(
            _ => Task.FromException<CapturedSpeechAudio>(new NoSpeechDetectedException()));

    internal static ValueTask EnqueueCaptureFailureAsync(ScriptedSpeechInputClient speechClient)
        => speechClient.Script.EnqueueRecordStepAsync(
            _ => Task.FromException<CapturedSpeechAudio>(
                new OperationCanceledException("Synthetic capture interruption.")));
}
