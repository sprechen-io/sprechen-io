using System.Diagnostics;
using System.Linq.Expressions;
using Google.Protobuf;
using Moq;
using Sprechen.Service.Grpc;
using Sprechen.Service.Options;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Xunit;
using static Sprechen.Service.Tests.Grpc.SpeechGrpcServiceSynthesisTestFixture;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

public sealed class SpeechGrpcServiceSynthesisTests
{
    private static readonly Expression<Func<ISpeechService, IAsyncEnumerable<AudioSynthesisChunk>>> SynthesizePcm =
        service => service.SynthesizeAsync(
            "hi",
            AudioMimeType.Pcm,
            It.IsAny<float>(),
            It.IsAny<string?>(),
            It.IsAny<TextToSpeechPolitenessLevel>(),
            It.IsAny<CancellationToken>());

    private readonly Mock<ISpeechService> _language = new();
    private readonly ISupportedLanguagesService _supportedLanguages =
        GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false).Object;

    [Fact]
    public async Task TextToSpeechToStream_MapsProtoMimeToCoreAndBack()
    {
        var sample = new byte[] { 0x7, 0x8 };

        _language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Wav,
                1.25f,
                It.IsAny<string?>(),
                It.IsAny<TextToSpeechPolitenessLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns(SingleChunk(sample, AudioMimeType.Wav));

        var request = CreateSynthesisRequest(mimeType: SprechenProto.AudioMimeType.AudioWav);
        request.SpeechRate = 1.25f;

        var writer = await SynthesizeAsync(CreateService(), request);

        var response = Assert.Single(writer.Items);
        Assert.Equal(SprechenProto.AudioMimeType.AudioWav, response.MimeType);
        Assert.Equal(ByteString.CopyFrom(sample), response.Data);
        _language.VerifyAll();
    }

    [Fact]
    public async Task TextToSpeechToStream_WhenSpeechRateIsMissing_UsesDefaultRate()
    {
        var sample = new byte[] { 0x2 };

        _language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Pcm,
                1.0f,
                "de",
                TextToSpeechPolitenessLevel.Unspecified,
                It.IsAny<CancellationToken>()))
            .Returns(SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        var request = CreateSynthesisRequest();

        var writer = await SynthesizeAsync(CreateService(), request);

        Assert.NotEmpty(writer.Items);
        _language.VerifyAll();
    }

    [Fact]
    public async Task TextToSpeechToStream_MapsPolitenessLevelToCore()
    {
        var sample = new byte[] { 0x1 };

        _language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Pcm,
                It.IsAny<float>(),
                "de",
                TextToSpeechPolitenessLevel.Informal,
                It.IsAny<CancellationToken>()))
            .Returns(SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        var request = CreateSynthesisRequest();
        request.PolitenessLevel = SprechenProto.TextToSpeechPolitenessLevel.TtsPolitenessInformal;

        var writer = await SynthesizeAsync(CreateService(), request);

        Assert.NotEmpty(writer.Items);
        _language.VerifyAll();
    }

    [Fact]
    public async Task TextToSpeechToStream_Pcm_IsChunkedForLowLatency()
    {
        var sample = CreateSample(5000);

        _language.Setup(SynthesizePcm)
            .Returns(SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        var request = CreateSynthesisRequest();

        var writer = await SynthesizeAsync(CreateService(), request);

        Assert.Equal(2, writer.Items.Count);
        Assert.All(writer.Items, r => Assert.Equal(SprechenProto.AudioMimeType.AudioPcm, r.MimeType));
        Assert.All(writer.Items, r => Assert.Equal(24_000, r.SampleRateHz));
        Assert.Equal(4096, writer.Items[0].Data.Length);
        Assert.Equal(904, writer.Items[1].Data.Length);

        var combined = new byte[sample.Length];
        writer.Items[0].Data.Span.CopyTo(combined);
        writer.Items[1].Data.Span.CopyTo(combined.AsSpan(writer.Items[0].Data.Length));
        Assert.Equal(sample, combined);
        _language.VerifyAll();
    }

    [Fact]
    public async Task TextToSpeechToStream_Pcm_WithAudioPacingEnabled_DelaysStreaming()
    {
        var sample = CreateSample(8192);

        _language.Setup(SynthesizePcm)
            .Returns(() => SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        var request = CreateSynthesisRequest();

        var pacedService = SpeechGrpcServiceTestFactory.Create(
            _language.Object,
            _supportedLanguages,
            new AudioPacingOptions { Enabled = true });
        var pacedWriter = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var pacedContext = GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream");
        var pacedSw = Stopwatch.StartNew();
        await pacedService.TextToSpeechToStream(request, pacedWriter, pacedContext);
        pacedSw.Stop();

        var unpacedService = SpeechGrpcServiceTestFactory.Create(
            _language.Object,
            _supportedLanguages,
            new AudioPacingOptions { Enabled = false });
        var unpacedWriter = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var unpacedContext = GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream");
        var unpacedSw = Stopwatch.StartNew();
        await unpacedService.TextToSpeechToStream(request, unpacedWriter, unpacedContext);
        unpacedSw.Stop();

        Assert.Equal(pacedWriter.Items.Count, unpacedWriter.Items.Count);
        Assert.Equal(2, pacedWriter.Items.Count);
        Assert.True(
            pacedSw.Elapsed >= unpacedSw.Elapsed + TimeSpan.FromMilliseconds(100),
            $"Expected paced streaming to be slower. paced={pacedSw.Elapsed.TotalMilliseconds:0}ms unpaced={unpacedSw.Elapsed.TotalMilliseconds:0}ms");

        _language.Verify(SynthesizePcm, Times.Exactly(2));
    }

    [Fact]
    public async Task TextToSpeechToStream_ClientCancellation_DoesNotThrow()
    {
        var sample = CreateSample(5000);

        _language.Setup(SynthesizePcm)
            .Returns(SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        using var cts = new CancellationTokenSource();
        var service = CreateService();
        var writer = new CancellingServerStreamWriter<SprechenProto.AudioResponse>(cts, cancelAfterWrites: 1);
        var context = GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream", cts.Token);
        var request = CreateSynthesisRequest();

        await service.TextToSpeechToStream(request, writer, context);

        Assert.Single(writer.Items);
        Assert.Equal(SprechenProto.AudioMimeType.AudioPcm, writer.Items[0].MimeType);
        Assert.Equal(24_000, writer.Items[0].SampleRateHz);
        _language.VerifyAll();
    }

    private SpeechGrpcService CreateService()
        => SpeechGrpcServiceTestFactory.Create(_language.Object, _supportedLanguages);

    private static byte[] CreateSample(int length)
    {
        var sample = new byte[length];
        for (var i = 0; i < sample.Length; i++)
        {
            sample[i] = (byte)(i % 256);
        }

        return sample;
    }

    private static async IAsyncEnumerable<AudioSynthesisChunk> SingleChunk(
        byte[] data, AudioMimeType mime, int sampleRateHz = 0)
    {
        await Task.Yield();
        yield return new AudioSynthesisChunk(data, mime, sampleRateHz);
    }
}
