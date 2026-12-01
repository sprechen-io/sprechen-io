namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class SpanOnlySpeechSampleRing(int maxLookbackMs) : SpeechSampleRing
{
    private readonly InMemorySpeechSampleRing _samples = new(maxLookbackMs);

    public override void WriteSamples(ReadOnlySpan<byte> samples) => _samples.WriteSamples(samples);

    public override SampleCursor OpenCursor(SampleCursorOrigin origin) => _samples.OpenCursor(origin);

    public override int Read(SampleCursor cursor, Span<byte> destination) => _samples.Read(cursor, destination);
}
