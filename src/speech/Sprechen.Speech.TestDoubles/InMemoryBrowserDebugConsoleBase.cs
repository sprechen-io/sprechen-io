namespace Sprechen.Speech.TestDoubles;

internal abstract class InMemoryBrowserDebugConsoleBase(bool trackDiagnosticSession) : IBrowserDebugConsole
{
    private readonly object _gate = new();
    private readonly List<string> _entries = [];
    private bool _enabled;
    private DiagnosticSessionState? _diagnosticSession;

    public bool Enabled
    {
        get
        {
            lock (_gate)
            {
                return _enabled;
            }
        }
    }

    public IReadOnlyList<string> Entries
    {
        get
        {
            lock (_gate)
            {
                return _entries.ToArray();
            }
        }
    }

    protected abstract bool IsDiagnosticsAdmitted { get; }

    protected DiagnosticSessionState? CurrentDiagnosticSession
    {
        get
        {
            lock (_gate)
            {
                return _diagnosticSession;
            }
        }
    }

    public ValueTask<bool> GetEnabledAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Enabled);
    }

    public ValueTask<bool> GetDiagnosticsAdmittedAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(IsDiagnosticsAdmitted);
    }

    public ValueTask SetEnabledAsync(bool enabled, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            _enabled = enabled;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask SetDiagnosticSessionAsync(DiagnosticSessionState state, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(state);
        cancellationToken.ThrowIfCancellationRequested();

        if (trackDiagnosticSession)
        {
            lock (_gate)
            {
                _diagnosticSession = state;
            }
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask WriteAsync(string scope, string message, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (_enabled || _diagnosticSession is { Enabled: true })
            {
                _entries.Add($"{scope.Trim()}: {message.Trim()}");
            }
        }

        return ValueTask.CompletedTask;
    }

    public Task WaitForEntryAsync(string expectedEntry, TimeSpan timeout)
    {
        return WaitForEntryAsync(expectedEntry, timeout, CancellationToken.None);
    }

    public Task WaitForEntryAsync(string expectedEntry, TimeSpan timeout, CancellationToken cancellationToken)
    {
        return WaitForEntryFromIndexAsync(expectedEntry, timeout, cancellationToken, firstEntryIndex: 0);
    }

    protected async Task WaitForEntryFromIndexAsync(
        string expectedEntry,
        TimeSpan timeout,
        CancellationToken cancellationToken,
        int firstEntryIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedEntry);

        if (timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "Timeout must be positive.");
        }

        var deadlineUtc = DateTimeOffset.UtcNow + timeout;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lock (_gate)
            {
                if (_entries.Skip(firstEntryIndex).Contains(expectedEntry, StringComparer.Ordinal))
                {
                    return;
                }
            }

            if (DateTimeOffset.UtcNow >= deadlineUtc)
            {
                throw new TimeoutException($"Browser debug entry was not observed within {timeout}: {expectedEntry}");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(10), cancellationToken).ConfigureAwait(false);
        }
    }
}
