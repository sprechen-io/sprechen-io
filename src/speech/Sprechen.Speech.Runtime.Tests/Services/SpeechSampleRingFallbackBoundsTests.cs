namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechSampleRingFallbackBoundsTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void ReadRightSized_RejectsMalformedCountWithoutAdvancing(int count)
    {
        var ring = new ReportedReadRing(count, [42]);
        var cursor = new SampleCursor(11);

        Assert.Throws<InvalidOperationException>(() => PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 2));
        Assert.Equal(new SampleCursor(11), cursor);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void ReadRightSized_RejectsInvalidBoundBeforeCallingRead(int maxBytes)
    {
        var ring = new ReportedReadRing(1, [42]);
        var cursor = new SampleCursor(11);

        Assert.Throws<ArgumentOutOfRangeException>(() => PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, maxBytes));
        Assert.False(ring.ReadCalled);
        Assert.Equal(new SampleCursor(11), cursor);
    }

    [Fact]
    public void ReadRightSized_LeavesCursorUnchangedOnOverflow()
    {
        var ring = new ReportedReadRing(1, [42]);
        var cursor = new SampleCursor(long.MaxValue);

        Assert.Throws<OverflowException>(() => PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 2));
        Assert.Equal(new SampleCursor(long.MaxValue), cursor);
    }

    [Fact]
    public void ReadRightSized_DoesNotReturnPreviousRentalBytesWhenReadUnderwrites()
    {
        var ring = new ReportedReadRing(2, [42]);
        var cursor = new SampleCursor(11);

        var result = PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 2);

        Assert.Equal(new byte[] { 42, 0 }, result);
        Assert.Equal(new SampleCursor(13), cursor);
    }

    [Fact]
    public void ReadRightSized_PropagatesAnExplicitOverrideException()
    {
        var ring = new ExplicitlyUnsupportedRing();
        var cursor = new SampleCursor(11);

        var error = Assert.Throws<NotSupportedException>(() => PcmRingChunkReader.ReadRightSizedChunk(ring, ref cursor, 2));
        Assert.Equal("Copy disabled by override.", error.Message);
        Assert.False(ring.ReadCalled);
        Assert.Equal(new SampleCursor(11), cursor);
    }

    private class ReportedReadRing(int count, byte[] result) : SpeechSampleRing
    {
        internal bool ReadCalled { get; private set; }

        public override void WriteSamples(ReadOnlySpan<byte> samples) { }

        public override SampleCursor OpenCursor(SampleCursorOrigin origin) => default;

        public override int Read(SampleCursor cursor, Span<byte> destination)
        {
            ReadCalled = true;
            result.CopyTo(destination);
            return count;
        }
    }

    private sealed class ExplicitlyUnsupportedRing() : ReportedReadRing(1, [42])
    {
        public override byte[]? ReadRightSized(ref SampleCursor cursor, int maxBytes)
            => throw new NotSupportedException("Copy disabled by override.");
    }
}
