using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Monstertacle.SharpQrs;
using Sprechen.Service.Application;
using Sprechen.Service.Application.Cqrs.SpeechConversation;
using Sprechen.Service.Application.Cqrs.SpeechTranscription;
using Sprechen.Service.Grpc;
using Sprechen.Service.Options;

namespace Sprechen.Service.Tests.Grpc.Endpoints;

internal static class GrpcRecognitionEndpointTestFactory
{
    public static SpeechToTextEndpoint CreateTextEndpoint(ISpeechToTextService speechToText)
    {
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages();
        return new SpeechToTextEndpoint(
            CreateTranscribeSpeechDispatcher(speechToText),
            GrpcEndpointTestFactory.CreateRequestValidator(supportedLanguages.Object),
            CreateDiagnosticsEmitter(),
            GrpcEndpointTestFactory.CreateExceptionMapper(),
            NullLogger<SpeechGrpcService>.Instance);
    }

    public static SpeechToTextStreamEndpoint CreateTranscriptStreamEndpoint(IConversationalSpeechToTextService language)
    {
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages();
        return new SpeechToTextStreamEndpoint(
            CreateStreamSpeechTranscriptDispatcher(language),
            GrpcEndpointTestFactory.CreateRequestValidator(supportedLanguages.Object),
            CreateDiagnosticsEmitter(),
            new SpeechToTextTranscriptStreamWriter(
                CreateDiagnosticsEmitter(),
                NullLogger<SpeechGrpcService>.Instance),
            GrpcEndpointTestFactory.CreateExceptionMapper(),
            NullLogger<SpeechGrpcService>.Instance);
    }

    public static SpeechToConversationStreamEndpoint CreateConversationStreamEndpoint(IConversationalSpeechToTextService language)
    {
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages();
        return new SpeechToConversationStreamEndpoint(
            CreateStreamSpeechConversationDispatcher(language),
            GrpcEndpointTestFactory.CreateRequestValidator(supportedLanguages.Object),
            new SpeechConversationEventStreamWriter(CreateDiagnosticsEmitter()),
            GrpcEndpointTestFactory.CreateExceptionMapper(),
            Microsoft.Extensions.Options.Options.Create(new ConversationStreamingOptions()),
            NullLogger<SpeechGrpcService>.Instance);
    }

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
}
