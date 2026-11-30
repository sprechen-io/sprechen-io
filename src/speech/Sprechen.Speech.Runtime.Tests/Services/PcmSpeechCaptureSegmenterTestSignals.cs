using System.Buffers.Binary;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class PcmSpeechCaptureSegmenterTestSignals
{
    private const int SampleRateHz = 16000;
    internal const int BytesPerSample = 2;
    internal const short SpeechSampleValue = 1000;

    internal static PcmSpeechCaptureSegmenter CreateCleanListeningSegmenter(
        int silenceDebounceMs,
        PcmSpeechCaptureSegmenterOptions options)
        => new(SpeechAudioMimeType.Pcm, silenceDebounceMs, options);

    internal static PcmSpeechCaptureSegmenter CreatePlaybackSegmenter(
        SpeechCaptureStartContext startContext,
        PcmSpeechCaptureSegmenterOptions options)
        => new(SpeechAudioMimeType.Pcm, silenceDebounceMs: 3000, startContext, options);

    internal static PcmSpeechCaptureSegmenterUpdate ProcessPlaybackChunk(
        PcmSpeechCaptureSegmenter segmenter,
        short sampleValue)
        => segmenter.ProcessChunk(CreatePcmChunk(durationMs: 20, sampleValue));

    internal static PcmSpeechCaptureSegmenterUpdate ProcessPlaybackChunks(
        PcmSpeechCaptureSegmenter segmenter,
        int count,
        short sampleValue)
    {
        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < count; i++)
        {
            update = ProcessPlaybackChunk(segmenter, sampleValue);
        }

        return update;
    }

    // Each call allocates a fresh chunk so tests can track individual chunks by reference.
    internal static byte[] CreateSilenceChunkMs(int durationMs)
    {
        var samples = durationMs * SampleRateHz / 1000;
        return new byte[samples * BytesPerSample];
    }

    internal static byte[] CreateSpeechChunkMs(int durationMs)
        => CreatePcmChunk(durationMs, SpeechSampleValue);

    internal static PcmSpeechCaptureSegmenterUpdate ProcessSpeechChunks(
        PcmSpeechCaptureSegmenter segmenter,
        int count)
    {
        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < count; i++)
        {
            update = segmenter.ProcessChunk(CreateSpeechChunkMs(20));
        }

        return update;
    }

    internal static PcmSpeechCaptureSegmenterUpdate ProcessSilenceUntilUtteranceCompletes(
        PcmSpeechCaptureSegmenter segmenter,
        int maxChunks)
    {
        PcmSpeechCaptureSegmenterUpdate update = default;
        for (var i = 0; i < maxChunks; i++)
        {
            update = segmenter.ProcessChunk(CreateSilenceChunkMs(20));
            if (update.CompletedUtterance is not null)
            {
                break;
            }
        }

        return update;
    }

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
