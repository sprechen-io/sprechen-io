using Microsoft.Extensions.DependencyInjection;
using Sprechen.Speech.App.CaptureRuntime.Extensions;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechSampleRingRightSizedReadTests
{
    private const int BytesPerMillisecond = InMemorySpeechSampleRing.SampleRateHz * InMemorySpeechSampleRing.BytesPerSample / 1000;

    [Fact]
    public void CaptureRuntime_SubstitutesARingThatOnlyImplementsRead()
    {
        var services = new ServiceCollection();
        services.AddScoped<SpeechSampleRing>(_ => new SpanOnlySpeechSampleRing(maxLookbackMs: 1));
        services.AddSpeechCaptureRuntime();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var ring = Assert.IsType<SpanOnlySpeechSampleRing>(scope.ServiceProvider.GetRequiredService<SpeechSampleRing>());
        var cursor = ring.OpenCursor(SampleCursorOrigin.Latest);
        ring.WriteSamples([2, 4]);
        var target = new byte[2];

        Assert.Equal(2, ring.Read(cursor, target));
        Assert.Equal(new byte[] { 2, 4 }, target);
        var result = PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 8);
        Assert.Equal(new byte[] { 2, 4 }, result);
        Assert.Equal(new SampleCursor(2), cursor);
        Assert.Null(PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 2));
        Assert.Equal(new SampleCursor(2), cursor);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadRightSized_AdvancesByExactLengthAndRemainsOwnedAfterOverwrite(bool spanOnly)
    {
        var ring = CreateRing(spanOnly);
        ring.WriteSamples([2, 4, 6, 8, 10, 12]);
        var cursor = ring.OpenCursor(SampleCursorOrigin.Earliest);

        var first = PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 4);
        Assert.Equal(new SampleCursor(4), cursor);
        var second = PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 4);
        Assert.Equal(new SampleCursor(6), cursor);
        ring.WriteSamples(new byte[BytesPerMillisecond]);

        Assert.Equal(new byte[] { 2, 4, 6, 8 }, first);
        Assert.Equal(new byte[] { 10, 12 }, second);
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(false, 6)]
    [InlineData(true, 2)]
    [InlineData(true, 6)]
    public void ReadRightSized_ReturnsNullWithoutMovingCaughtUpOrFutureCursor(bool spanOnly, long offset)
    {
        var ring = CreateRing(spanOnly);
        ring.WriteSamples([2, 4]);
        var originalCursor = new SampleCursor(offset);
        var cursor = originalCursor;

        Assert.Null(PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 4));
        Assert.Equal(originalCursor, cursor);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadRightSized_ReportsStaleCursorWithoutMovingIt(bool spanOnly)
    {
        var ring = CreateRing(spanOnly);
        ring.WriteSamples([2, 4]);
        var originalCursor = ring.OpenCursor(SampleCursorOrigin.Earliest);
        var cursor = originalCursor;
        ring.WriteSamples(new byte[BytesPerMillisecond]);

        var failure = Assert.Throws<RingCursorStaleException>(() => PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 4));
        Assert.Equal(originalCursor.SampleIndex, failure.RequestedSampleIndex);
        Assert.Equal(2, failure.EarliestRetainedSampleIndex);
        Assert.Equal(originalCursor, cursor);
    }

    private static SpeechSampleRing CreateRing(bool spanOnly)
        => spanOnly ? new SpanOnlySpeechSampleRing(maxLookbackMs: 1) : new InMemorySpeechSampleRing(maxLookbackMs: 1);
}
