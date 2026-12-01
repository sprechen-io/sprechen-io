using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(CaptureDiagnosticsReportTests))]
public sealed class CaptureDiagnosticsTurnIdTests
{
    [Fact]
    public async Task AnArmedAttempt_CarriesItsTurnId_SoTheReportJoinsTheRecognition()
    {
        var reporter = new CapturingReporter();
        var trace = new ActiveCaptureTrace(new SilentDebugConsole(), NullLogger.Instance, reporter);

        await trace.RecordArmedAsync();
        await trace.RecordNoSpeechAsync();

        var turnId = Assert.Single(reporter.Reports).TurnId;
        Assert.True(
            Guid.TryParseExact(turnId, "N", out _),
            $"expected a new per-turn id, got: {turnId ?? "<null>"}");
    }

    [Fact]
    public async Task EveryArming_MintsANewTurnId()
    {
        var reporter = new CapturingReporter();
        var trace = new ActiveCaptureTrace(new SilentDebugConsole(), NullLogger.Instance, reporter);

        await trace.RecordArmedAsync();
        await trace.RecordNoSpeechAsync();
        await trace.RecordArmedAsync();
        await trace.RecordNoSpeechAsync();

        Assert.Equal(2, reporter.Reports.Count);
        Assert.NotEqual(reporter.Reports[0].TurnId, reporter.Reports[1].TurnId);
    }

    [Fact]
    public async Task AFaultBeforeArming_CarriesNoTurnId_InsteadOfBorrowingThePreviousTurns()
    {
        var reporter = new CapturingReporter();
        var trace = new ActiveCaptureTrace(new SilentDebugConsole(), NullLogger.Instance, reporter);

        await trace.RecordArmedAsync();
        await trace.RecordNoSpeechAsync();

        // Die wiederverwendete Spur darf einen Fehler vor dem nächsten Scharfstellen
        // nicht über die alte Kennung mit dem vorherigen Versuch verbinden.
        await trace.RecordFailureAsync(new InvalidOperationException("mic gate"));

        Assert.Equal(2, reporter.Reports.Count);
        Assert.NotNull(reporter.Reports[0].TurnId);
        Assert.Null(reporter.Reports[1].TurnId);
    }
}
