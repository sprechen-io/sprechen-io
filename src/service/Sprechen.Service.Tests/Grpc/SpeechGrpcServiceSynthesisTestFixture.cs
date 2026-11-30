using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.Grpc.Endpoints;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

internal static class SpeechGrpcServiceSynthesisTestFixture
{
    internal static SprechenProto.TextRequest CreateSynthesisRequest(
        string text = "hi",
        string languageCode = "de",
        SprechenProto.AudioMimeType mimeType = SprechenProto.AudioMimeType.AudioPcm)
        => new()
        {
            Text = text,
            LanguageCode = languageCode,
            DesiredMimeType = mimeType
        };

    internal static async Task<RecordingServerStreamWriter<SprechenProto.AudioResponse>> SynthesizeAsync(
        SpeechGrpcService service,
        SprechenProto.TextRequest request)
    {
        var writer = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        await service.TextToSpeechToStream(
            request, writer, GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream"));
        return writer;
    }
}
