using System.Buffers.Binary;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class PcmSpeechCaptureSegmenterTestSignals
{
    private const int SampleRateHz = 16000;
    internal const int BytesPerSample = 2;
    internal const short SpeechSampleValue = 1000;

    // Each call allocates a fresh chunk so tests can track individual chunks by reference.
    internal static byte[] CreateSilenceChunkMs(int durationMs)
    {
        var samples = durationMs * SampleRateHz / 1000;
        return new byte[samples * BytesPerSample];
    }

    internal static byte[] CreateSpeechChunkMs(int durationMs)
        => CreatePcmChunk(durationMs, SpeechSampleValue);

    internal static byte[] CreatePcmChunk(int durationMs, short sampleValue)
    {
        var samples = durationMs * SampleRateHz / 1000;
        var buffer = new byte[samples * BytesPerSample];

        for (var i = 0; i < samples; i++)
        {
            var offset = i * BytesPerSample;
            BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(offset, BytesPerSample), sampleValue);
        }

        return buffer;
    }
}
