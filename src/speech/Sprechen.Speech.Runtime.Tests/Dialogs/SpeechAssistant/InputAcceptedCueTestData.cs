using Moq;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class InputAcceptedCueTestData
{
    internal static CapturedSpeechAudio Utterance() =>
        new(SpeechAudioMimeType.Pcm, [Array.Empty<byte>()]);

    internal static Mock<ISpeechCaptureRecordingIndicator> CreateRecordingIndicatorSpy()
    {
        var indicator = new Mock<ISpeechCaptureRecordingIndicator>();
        indicator
            .Setup(i => i.BeginRecordingAsync())
            .Returns(new ValueTask<IAsyncDisposable>(Mock.Of<IAsyncDisposable>()));
        indicator
            .Setup(i => i.EnsureStoppedAsync())
            .Returns(ValueTask.CompletedTask);
        indicator
            .Setup(i => i.PlayInputAcceptedCueAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        return indicator;
    }
}
