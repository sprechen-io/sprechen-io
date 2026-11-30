using Microsoft.Extensions.Logging;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal sealed class BrowserTraceTestFixture<TTrace>(Func<IBrowserDebugConsole, ILogger<TTrace>, TTrace> createTrace)
{
    public async Task<CapturingLogEntry> CaptureStructuredWriteAsync(
        string browserScope,
        string browserMessage,
        Func<TTrace, ValueTask> write)
    {
        var console = BrowserTraceConsoleMock.ExpectWrite(browserScope, browserMessage);
        var logger = new CapturingLogger<TTrace>();

        await AssertConsoleWriteAsync(console, logger, write);

        return Assert.Single(logger.Entries);
    }

    public Task AssertConsoleFailureIsSwallowedAsync(Func<TTrace, ValueTask> write)
        => AssertConsoleWriteAsync(BrowserTraceConsoleMock.ThrowOnWrite(), new CapturingLogger<TTrace>(), write);

    public async Task AssertConsoleCancellationIsSwallowedAsync(Func<TTrace, ValueTask> write)
    {
        using var sinkCancellation = new CancellationTokenSource();
        sinkCancellation.Cancel();
        var console = BrowserTraceConsoleMock.CancelWrite(sinkCancellation.Token);

        await AssertConsoleWriteAsync(console, new CapturingLogger<TTrace>(), write);
    }

    public async Task AssertConsoleCallerCancellationAsync(Func<TTrace, CancellationToken, ValueTask> write)
    {
        using var callerCancellation = new CancellationTokenSource();
        var console = BrowserTraceConsoleMock.CancelCallerOnWrite(callerCancellation);
        var trace = createTrace(console.Object, new CapturingLogger<TTrace>());

        await AssertCallerCancellationAsync(write, trace, callerCancellation.Token);

        console.VerifyAll();
    }

    public Task AssertLoggerFailureIsSwallowedAsync(
        string browserScope,
        string browserMessage,
        Func<TTrace, ValueTask> write)
    {
        var console = BrowserTraceConsoleMock.ExpectWrite(browserScope, browserMessage);
        var loggerFailure = new InvalidOperationException("logger failed");
        var logger = new CallbackLogger<TTrace>(() => throw loggerFailure);

        return AssertConsoleWriteAsync(console, logger, write);
    }

    public async Task AssertLoggerCallerCancellationAsync(Func<TTrace, CancellationToken, ValueTask> write)
    {
        using var callerCancellation = new CancellationTokenSource();
        var console = BrowserTraceConsoleMock.CreateStrict();
        var logger = new CallbackLogger<TTrace>(callerCancellation.Cancel);
        var trace = createTrace(console.Object, logger);

        await AssertCallerCancellationAsync(write, trace, callerCancellation.Token);

        console.VerifyNoOtherCalls();
    }

    private async Task AssertConsoleWriteAsync(
        Mock<IBrowserDebugConsole> console,
        ILogger<TTrace> logger,
        Func<TTrace, ValueTask> write)
    {
        await write(createTrace(console.Object, logger));

        console.VerifyAll();
    }

    private static async Task AssertCallerCancellationAsync(
        Func<TTrace, CancellationToken, ValueTask> write,
        TTrace trace,
        CancellationToken callerToken)
    {
        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await write(trace, callerToken));

        Assert.Equal(callerToken, exception.CancellationToken);
    }
}
