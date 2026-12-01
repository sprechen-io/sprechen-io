using Microsoft.Extensions.Logging;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class StructuredCapturingLogger<T> : ILogger<T>
{
    private readonly List<StructuredLogEntry> _entries = [];

    public IReadOnlyList<StructuredLogEntry> Entries => _entries;

    public IDisposable BeginScope<TState>(TState state) where TState : notnull
        => NullScope.Instance;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        _entries.Add(new StructuredLogEntry(logLevel, CapturingLogger<T>.CaptureValues(state), eventId));
    }
}

