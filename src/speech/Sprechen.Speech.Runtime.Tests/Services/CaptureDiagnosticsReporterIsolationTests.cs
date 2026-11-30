using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(CaptureDiagnosticsReportTests))]
public sealed class CaptureDiagnosticsReporterIsolationTests
{
    [Fact]
    public async Task ReporterFailure_DoesNotBreakTheCapture()
    {
        var trace = new ActiveCaptureTrace(new SilentDebugConsole(), NullLogger.Instance, new ThrowingReporter());

        await trace.RecordArmedAsync();

        // Optionale Diagnosefehler dürfen den Aufnahmeabschluss nicht scheitern lassen.
        await trace.RecordNoSpeechAsync();
    }

    [Fact]
    public async Task ReporterThatNeverCompletes_DoesNotOwnTheCaptureTerminal()
    {
        var reporter = new NeverCompletingCaptureDiagnosticsReporter();
        var trace = new ActiveCaptureTrace(new SilentDebugConsole(), NullLogger.Instance, reporter);

        await trace.RecordArmedAsync();
        var terminal = trace.RecordNoSpeechAsync().AsTask();

        await reporter.ReportStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await terminal.WaitAsync(TimeSpan.FromSeconds(2));
    }
}
