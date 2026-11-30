using Microsoft.Extensions.Logging;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class BrowserDebugConsoleSpeechClientTraceTests
{
    private static readonly BrowserTraceTestFixture<BrowserDebugConsoleSpeechClientTrace> Fixture =
        new((console, logger) => new BrowserDebugConsoleSpeechClientTrace(console, logger));

    [Fact]
    public async Task WriteAsync_WhenCorrelationIdIsPresent_WritesStructuredMessageToBrowserAndLogger()
    {
        var entry = await Fixture.CaptureStructuredWriteAsync(
            "speech-conversation",
            "cid=cid-123 speech-to-conversation-stream started",
            trace => trace.WriteAsync(
                "speech-conversation",
                LogLevel.Information,
                "cid-123",
                "speech-to-conversation-stream started",
                CancellationToken.None));

        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal("speech-conversation", entry.Values["Scope"]);
        Assert.Equal("cid-123", entry.Values["CorrelationId"]);
        Assert.Equal("speech-to-conversation-stream started", entry.Values["Message"]);
    }

    [Fact]
    public Task WriteAsync_WhenBrowserConsoleThrows_DoesNotPropagate()
        => Fixture.AssertConsoleFailureIsSwallowedAsync(WriteStreamFailureAsync);

    [Fact]
    public Task WriteAsync_WhenBrowserConsoleCancelsWithoutCallerCancellation_DoesNotPropagate()
        => Fixture.AssertConsoleCancellationIsSwallowedAsync(WriteStreamFailureAsync);

    [Fact]
    public Task WriteAsync_WhenLoggerThrows_StillWritesToBrowserAndDoesNotPropagate()
        => Fixture.AssertLoggerFailureIsSwallowedAsync(
            "speech-conversation",
            "cid=cid-123 speech-to-conversation-stream failed",
            trace => trace.WriteAsync(
                "speech-conversation",
                LogLevel.Error,
                "cid-123",
                "speech-to-conversation-stream failed",
                CancellationToken.None));

    [Fact]
    public Task WriteAsync_WhenBrowserConsoleCancelsCallerButCompletesSuccessfully_PropagatesCancellation()
        => Fixture.AssertConsoleCallerCancellationAsync(WriteStreamCancellationAsync);

    [Fact]
    public Task WriteAsync_WhenLoggerCancelsCaller_PropagatesBeforeBrowserWrite()
        => Fixture.AssertLoggerCallerCancellationAsync(WriteStreamCancellationAsync);

    private static ValueTask WriteStreamCancellationAsync(
        BrowserDebugConsoleSpeechClientTrace trace,
        CancellationToken callerToken)
        => trace.WriteAsync(
            "speech-conversation",
            LogLevel.Warning,
            "cid-123",
            "speech-to-conversation-stream cancelled",
            callerToken);

    private static ValueTask WriteStreamFailureAsync(BrowserDebugConsoleSpeechClientTrace trace)
        => trace.WriteAsync(
            "speech-conversation",
            LogLevel.Warning,
            "cid-123",
            "speech-to-conversation-stream failed",
            CancellationToken.None);
}
