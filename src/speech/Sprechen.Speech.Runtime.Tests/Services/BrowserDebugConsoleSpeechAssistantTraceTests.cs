using Microsoft.Extensions.Logging;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class BrowserDebugConsoleSpeechAssistantTraceTests
{
    [Fact]
    public async Task WriteAsync_WhenCalled_WritesStructuredMessageToBrowserAndLogger()
    {
        var browserDebugConsole = BrowserTraceConsoleMock.ExpectWrite(
            "speech-assistant",
            "cid=cid-123 level=info scope=FormsCatalogEffect application catalog started");

        var logger = new CapturingLogger<BrowserDebugConsoleSpeechAssistantTrace>();

        var trace = new BrowserDebugConsoleSpeechAssistantTrace(browserDebugConsole.Object, logger);

        await trace.WriteAsync(
            "cid-123",
            SpeechAssistantTraceScope.FormsCatalogEffect,
            SpeechAssistantTraceLevel.Information,
            "application catalog started",
            CancellationToken.None);

        browserDebugConsole.VerifyAll();
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal("cid-123", entry.Values["CorrelationId"]);
        Assert.Equal(SpeechAssistantTraceScope.FormsCatalogEffect, entry.Values["Scope"]);
        Assert.Equal("application catalog started", entry.Values["Message"]);
    }

    [Fact]
    public async Task WriteAsync_WhenBrowserConsoleThrows_DoesNotPropagate()
    {
        var browserDebugConsole = BrowserTraceConsoleMock.ThrowOnWrite();

        var trace = CreateTrace(browserDebugConsole.Object);

        await trace.WriteAsync(
            "cid-123",
            SpeechAssistantTraceScope.WakeWordEffect,
            SpeechAssistantTraceLevel.Warning,
            "wake word detection failed",
            CancellationToken.None);

        browserDebugConsole.VerifyAll();
    }

    [Fact]
    public async Task WriteAsync_WhenBrowserConsoleCancelsWithoutCallerCancellation_DoesNotPropagate()
    {
        using var sinkCancellation = new CancellationTokenSource();
        sinkCancellation.Cancel();
        var browserDebugConsole = BrowserTraceConsoleMock.CancelWrite(sinkCancellation.Token);

        var trace = CreateTrace(browserDebugConsole.Object);

        await trace.WriteAsync(
            "cid-123",
            SpeechAssistantTraceScope.WakeWordEffect,
            SpeechAssistantTraceLevel.Warning,
            "wake word detection failed",
            CancellationToken.None);

        browserDebugConsole.VerifyAll();
    }

    [Fact]
    public async Task WriteAsync_WhenBrowserConsoleCancelsCallerButCompletesSuccessfully_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var browserDebugConsole = BrowserTraceConsoleMock.CancelCallerOnWrite(cancellation);

        var trace = CreateTrace(browserDebugConsole.Object);

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await trace.WriteAsync(
                "cid-123",
                SpeechAssistantTraceScope.WakeWordEffect,
                SpeechAssistantTraceLevel.Warning,
                "wake word detection cancelled",
                cancellation.Token));

        Assert.Equal(cancellation.Token, exception.CancellationToken);
        browserDebugConsole.VerifyAll();
    }

    [Fact]
    public async Task WriteAsync_WhenLoggerThrows_StillWritesToBrowserAndDoesNotPropagate()
    {
        var browserDebugConsole = BrowserTraceConsoleMock.ExpectWrite(
            "speech-assistant",
            "cid=cid-123 level=error scope=SelectionDialogRuntime selection failed");

        var loggerFailure = new InvalidOperationException("logger failed");
        var trace = new BrowserDebugConsoleSpeechAssistantTrace(
            browserDebugConsole.Object,
            new CallbackLogger<BrowserDebugConsoleSpeechAssistantTrace>(() => throw loggerFailure));

        await trace.WriteAsync(
            "cid-123",
            SpeechAssistantTraceScope.SelectionDialogRuntime,
            SpeechAssistantTraceLevel.Error,
            "selection failed",
            CancellationToken.None);

        browserDebugConsole.VerifyAll();
    }

    [Fact]
    public async Task WriteAsync_WhenLoggerObservesCallerCancellation_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var browserDebugConsole = BrowserTraceConsoleMock.CreateStrict();
        var trace = new BrowserDebugConsoleSpeechAssistantTrace(
            browserDebugConsole.Object,
            new CallbackLogger<BrowserDebugConsoleSpeechAssistantTrace>(cancellation.Cancel));

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await trace.WriteAsync(
                "cid-123",
                SpeechAssistantTraceScope.SelectionDialogRuntime,
                SpeechAssistantTraceLevel.Warning,
                "selection cancelled",
                cancellation.Token));

        Assert.Equal(cancellation.Token, exception.CancellationToken);
        browserDebugConsole.VerifyNoOtherCalls();
    }

    private static BrowserDebugConsoleSpeechAssistantTrace CreateTrace(IBrowserDebugConsole browserDebugConsole)
        => new(browserDebugConsole, new CapturingLogger<BrowserDebugConsoleSpeechAssistantTrace>());
}
