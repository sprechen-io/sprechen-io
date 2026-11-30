using Grpc.Core;
using Sprechen.Proto;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.Tests.TestDoubles;
using GrpcSpeechConversationEvent = Sprechen.Proto.SpeechConversationEventMessage;
using Sprechen.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class SpeechStreamingTestFixture
{
    internal static SpeechConversationEventMessage CreateTranscriptUpdate(string text)
    {
        return new SpeechConversationEventMessage
        {
            TranscriptUpdate = new SpeechConversationTranscriptUpdate
            {
                Text = text
            }
        };
    }

    internal static SpeechConversationEventMessage CreateTranscriptFinalized(string text)
    {
        return new SpeechConversationEventMessage
        {
            TranscriptFinalized = new SpeechConversationTranscriptFinalized
            {
                Text = text
            }
        };
    }

    internal static ControlledSpeechAudioChunkSource CreatePcmChunkSource(bool autoCompleteOnStop = true)
    {
        return new ControlledSpeechAudioChunkSource(SpeechAudioMimeType.Pcm)
        {
            AutoCompleteOnStop = autoCompleteOnStop
        };
    }

    internal static AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> CreateSpeechCall(
        IClientStreamWriter<AudioChunk> requestWriter,
        params GrpcSpeechConversationEvent[] responses)
    {
        return CreateSpeechCall(requestWriter, SequenceAsyncStreamReader<GrpcSpeechConversationEvent>.RespectingCancellation(responses));
    }

    internal static AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> CreateSpeechCall(
        IClientStreamWriter<AudioChunk> requestWriter,
        IAsyncStreamReader<GrpcSpeechConversationEvent> responseReader,
        Func<Status>? getStatus = null)
    {
        return new AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent>(
            requestWriter,
            responseReader,
            Task.FromResult(new Metadata()),
            getStatus ?? (() => new Status(StatusCode.OK, string.Empty)),
            () => new Metadata(),
            () => { });
    }

    internal static BrowserDebugConsoleSpeechClientTrace CreateTrace(InMemoryBrowserDebugConsole? browserDebugConsole = null)
    {
        return new BrowserDebugConsoleSpeechClientTrace(
            browserDebugConsole ?? new InMemoryBrowserDebugConsole(),
            new RecordingLogger<BrowserDebugConsoleSpeechClientTrace>());
    }
}
