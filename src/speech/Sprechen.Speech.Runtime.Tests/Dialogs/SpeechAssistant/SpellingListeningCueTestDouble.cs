using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpellingListeningCueTestDouble
{
    public static ISpeechCaptureRecordingIndicator Create(List<string> auditoryEvents)
    {
        var earcon = new Mock<IEarconPlayer>(MockBehavior.Strict);
        earcon
            .Setup(player => player.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()))
            .Callback((EarconId id, CancellationToken _) => auditoryEvents.Add($"earcon:{id}"))
            .Returns(ValueTask.CompletedTask);

        var innerIndicator = new Mock<ISpeechCaptureRecordingIndicator>(MockBehavior.Strict);
        innerIndicator
            .Setup(indicator => indicator.BeginRecordingAsync())
            .Callback(() => auditoryEvents.Add("recording:begin"))
            .Returns(new ValueTask<IAsyncDisposable>(Mock.Of<IAsyncDisposable>()));
        return new ListeningCueRecordingIndicatorDecorator(
            innerIndicator.Object,
            earcon.Object,
            NullLogger<ListeningCueRecordingIndicatorDecorator>.Instance);
    }
}
