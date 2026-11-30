using static Sprechen.Speech.Runtime.Tests.Services.WakeWordTelemetryForwardingSinkTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(WakeWordTelemetrySinkTestCollection))]
public sealed class WakeWordTelemetryStitchRoutingTests
{
    [Fact]
    public async Task Stitch_Attached_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordStitchAsync(
            new WakeWordStitchEvent(CorrelationId, WakeWordStitchPhase.Attached, 0, 12, 5),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceScope.PostWakeWordRecovery, entry.Scope);
        Assert.Equal("wake stitched stitchedLen=12 commandTextLen=5", entry.Message);
    }

    [Fact]
    public async Task Stitch_Started_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordStitchAsync(
            new WakeWordStitchEvent(CorrelationId, WakeWordStitchPhase.Started, 7, 0, 0),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal("wake carried prefixLen=7", entry.Message);
    }

    [Fact]
    public async Task Stitch_Expired_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordStitchAsync(
            new WakeWordStitchEvent(CorrelationId, WakeWordStitchPhase.Expired, 5, 0, 0),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal("wake stitch expired previousPrefixLen=5", entry.Message);
    }

    [Fact]
    public async Task Stitch_NoOp_WritesExpectedTrace()
    {
        var (sink, trace, _) = CreateSink();

        await sink.RecordStitchAsync(
            new WakeWordStitchEvent(CorrelationId, WakeWordStitchPhase.NoOp, 4, 0, 0),
            CancellationToken.None);

        var entry = Assert.Single(trace.Entries);
        Assert.Equal("wake stitch noop transcriptLen=4", entry.Message);
    }
}
