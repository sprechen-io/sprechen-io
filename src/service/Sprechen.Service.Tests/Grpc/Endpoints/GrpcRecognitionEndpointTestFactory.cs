using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Monstertacle.SharpQrs;
using Sprechen.Service.Application;
using Sprechen.Service.Application.Cqrs.SpeechConversation;
using Sprechen.Service.Application.Cqrs.SpeechTranscription;
using Sprechen.Service.Grpc;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc.Endpoints;

internal static class GrpcRecognitionEndpointTestFactory
{
    public static SpeechRecognitionDiagnosticsEmitter CreateDiagnosticsEmitter()
        => CreateDiagnosticsEmitter(NullLogger<SpeechGrpcService>.Instance);

    public static SpeechRecognitionDiagnosticsEmitter CreateDiagnosticsEmitter(ILogger<SpeechGrpcService> logger)
        => new(Microsoft.Extensions.Options.Options.Create(new SpeechProviderOptions()));

    public static ICommandDispatcher CreateTranscribeSpeechDispatcher(ISpeechToTextService speechToText)
    {
        var dispatcher = new CommandDispatcher();
        dispatcher.Register<TranscribeSpeechCommand, TranscribeSpeechResult>(
            new TranscribeSpeechCommandHandler(speechToText, NullLogger<TranscribeSpeechCommandHandler>.Instance));
        return dispatcher;
    }

    public static ICommandDispatcher CreateStreamSpeechTranscriptDispatcher(IConversationalSpeechToTextService conversational)
    {
        var dispatcher = new CommandDispatcher();
        dispatcher.Register<StreamSpeechTranscriptCommand, IAsyncEnumerable<SpeechConversationEvent>>(
            new StreamSpeechTranscriptCommandHandler(conversational));
        return dispatcher;
    }

    public static ICommandDispatcher CreateStreamSpeechConversationDispatcher(IConversationalSpeechToTextService conversational)
    {
        var dispatcher = new CommandDispatcher();
        dispatcher.Register<StreamSpeechConversationCommand, IAsyncEnumerable<SpeechConversationEvent>>(
            new StreamSpeechConversationCommandHandler(conversational));
        return dispatcher;
    }

    public static SequenceAsyncStreamReader<SprechenProto.AudioChunk> CreatePcmRequestStream()
    {
        return new SequenceAsyncStreamReader<SprechenProto.AudioChunk>(
            new[]
            {
                new SprechenProto.AudioChunk
                {
                    Data = Google.Protobuf.ByteString.CopyFrom(new byte[] { 0x1, 0x2 }),
                    MimeType = SprechenProto.AudioMimeType.AudioPcm,
                    LanguageCode = "de",
                }
            });
    }
}
