namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class InMemoryBrowserDebugConsole() : InMemoryBrowserDebugConsoleBase(trackDiagnosticSession: true)
{
    internal static async Task<InMemoryBrowserDebugConsole> CreateEnabledAsync()
    {
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);
        return browserDebugConsole;
    }

    /// <summary>
    /// Erlaubt Berichte unabhängig von der standardmäßig ausgeschalteten Debugausgabe.
    /// Tests können diese Freigabe getrennt setzen.
    /// </summary>
    public bool DiagnosticsAdmitted { get; set; } = true;

    protected override bool IsDiagnosticsAdmitted => DiagnosticsAdmitted;

    public bool DiagnosticSession => LastDiagnosticSession is { Enabled: true };

    public DiagnosticSessionState? LastDiagnosticSession => CurrentDiagnosticSession;

    public Task WaitForEntryAsync(
        string expectedEntry,
        TimeSpan timeout,
        CancellationToken cancellationToken,
        int firstEntryIndex = 0)
    {
        return WaitForEntryFromIndexAsync(expectedEntry, timeout, cancellationToken, firstEntryIndex);
    }
}
