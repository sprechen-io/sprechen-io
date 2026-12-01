using Sprechen.Speech.TestDoubles;

namespace Sprechen.Voice.App.Tests.TestDoubles;

internal sealed class InMemoryBrowserDebugConsole() : InMemoryBrowserDebugConsoleBase(trackDiagnosticSession: false)
{
    // Dieses Testdouble lässt Diagnosen unabhängig von der aktivierten Konsolenausgabe zu.
    protected override bool IsDiagnosticsAdmitted => true;
}
