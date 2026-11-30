using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class TextToSpeechPlaybackTestFixture
{
    public static TextToSpeechPcmStreamPlayer CreatePcmStreamPlayer(IPcmAudioPlayer pcmPlayer)
    {
        var playback = new PcmAudioPlaybackLifecycle(
            pcmPlayer,
            NullLogger<PcmAudioPlaybackLifecycle>.Instance);
        return new TextToSpeechPcmStreamPlayer(playback, new TtsOutputLoudnessMakeup());
    }
}
