using Moq;
using Moq.Language.Flow;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal static class BrowserTraceConsoleMock
{
    public static Mock<IBrowserDebugConsole> CreateStrict() => new(MockBehavior.Strict);

    public static Mock<IBrowserDebugConsole> ExpectWrite(string scope, string message)
    {
        var console = CreateStrict();
        console.Setup(sink => sink.WriteAsync(scope, message, It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        return console;
    }

    public static Mock<IBrowserDebugConsole> ThrowOnWrite()
    {
        var console = CreateStrict();
        SetupAnyWrite(console).Throws(new InvalidOperationException("boom"));
        return console;
    }

    public static Mock<IBrowserDebugConsole> CancelWrite(CancellationToken sinkCancellationToken)
    {
        var console = CreateStrict();
        SetupAnyWrite(console).Returns(new ValueTask(Task.FromCanceled(sinkCancellationToken)));
        return console;
    }

    public static Mock<IBrowserDebugConsole> CancelCallerOnWrite(CancellationTokenSource callerCancellation)
    {
        var console = CreateStrict();
        console.Setup(sink => sink.WriteAsync(It.IsAny<string>(), It.IsAny<string>(), callerCancellation.Token))
            .Returns(() =>
            {
                callerCancellation.Cancel();
                return ValueTask.CompletedTask;
            });
        return console;
    }

    private static ISetup<IBrowserDebugConsole, ValueTask> SetupAnyWrite(Mock<IBrowserDebugConsole> console)
    {
        return console.Setup(sink => sink.WriteAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()));
    }
}
