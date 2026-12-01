using System.Diagnostics;
using Sprechen.Service.Grpc;
using Sprechen.Service.Options;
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

    internal static async Task<(RecordingServerStreamWriter<SprechenProto.AudioResponse> Writer, Stopwatch Stopwatch)> MeasureSynthesisAsync(
        ISpeechService language,
        ISupportedLanguagesService supportedLanguages,
        SprechenProto.TextRequest request,
        bool pacingEnabled)
    {
        var service = SpeechGrpcServiceTestFactory.Create(
            language, supportedLanguages, new AudioPacingOptions { Enabled = pacingEnabled });
        var writer = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream");
        var stopwatch = Stopwatch.StartNew();
        await service.TextToSpeechToStream(request, writer, context);
        stopwatch.Stop();
        return (writer, stopwatch);
    }
}
