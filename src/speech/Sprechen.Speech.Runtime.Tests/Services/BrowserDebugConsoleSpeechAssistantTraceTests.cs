using Microsoft.Extensions.Logging;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class BrowserDebugConsoleSpeechAssistantTraceTests
{
    private static readonly BrowserTraceTestFixture<BrowserDebugConsoleSpeechAssistantTrace> Fixture =
        new((console, logger) => new BrowserDebugConsoleSpeechAssistantTrace(console, logger));

    [Fact]
    public async Task WriteAsync_WhenCalled_WritesStructuredMessageToBrowserAndLogger()
    {
        var entry = await Fixture.CaptureStructuredWriteAsync(
            "speech-assistant",
            "cid=cid-123 level=info scope=FormsCatalogEffect application catalog started",
            trace => trace.WriteAsync(
                "cid-123",
                SpeechAssistantTraceScope.FormsCatalogEffect,
                SpeechAssistantTraceLevel.Information,
                "application catalog started",
                CancellationToken.None));

        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal("cid-123", entry.Values["CorrelationId"]);
        Assert.Equal(SpeechAssistantTraceScope.FormsCatalogEffect, entry.Values["Scope"]);
        Assert.Equal("application catalog started", entry.Values["Message"]);
    }

    [Fact]
    public Task WriteAsync_WhenBrowserConsoleThrows_DoesNotPropagate()
        => Fixture.AssertConsoleFailureIsSwallowedAsync(WriteWakeWordFailureAsync);

    [Fact]
    public Task WriteAsync_WhenBrowserConsoleCancelsWithoutCallerCancellation_DoesNotPropagate()
        => Fixture.AssertConsoleCancellationIsSwallowedAsync(WriteWakeWordFailureAsync);

    [Fact]
    public Task WriteAsync_WhenBrowserConsoleCancelsCallerButCompletesSuccessfully_PropagatesCancellation()
        => Fixture.AssertConsoleCallerCancellationAsync((trace, callerToken) => trace.WriteAsync(
            "cid-123",
            SpeechAssistantTraceScope.WakeWordEffect,
            SpeechAssistantTraceLevel.Warning,
            "wake word detection cancelled",
            callerToken));

    [Fact]
    public Task WriteAsync_WhenLoggerThrows_StillWritesToBrowserAndDoesNotPropagate()
        => Fixture.AssertLoggerFailureIsSwallowedAsync(
            "speech-assistant",
            "cid=cid-123 level=error scope=SelectionDialogRuntime selection failed",
            trace => trace.WriteAsync(
                "cid-123",
                SpeechAssistantTraceScope.SelectionDialogRuntime,
                SpeechAssistantTraceLevel.Error,
                "selection failed",
                CancellationToken.None));

    [Fact]
    public Task WriteAsync_WhenLoggerObservesCallerCancellation_PropagatesCancellation()
        => Fixture.AssertLoggerCallerCancellationAsync((trace, callerToken) => trace.WriteAsync(
            "cid-123",
            SpeechAssistantTraceScope.SelectionDialogRuntime,
            SpeechAssistantTraceLevel.Warning,
            "selection cancelled",
            callerToken));

    private static ValueTask WriteWakeWordFailureAsync(BrowserDebugConsoleSpeechAssistantTrace trace)
        => trace.WriteAsync(
            "cid-123",
            SpeechAssistantTraceScope.WakeWordEffect,
            SpeechAssistantTraceLevel.Warning,
            "wake word detection failed",
            CancellationToken.None);
}
