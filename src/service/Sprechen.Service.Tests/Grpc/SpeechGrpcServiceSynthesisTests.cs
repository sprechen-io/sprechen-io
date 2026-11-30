using System.Diagnostics;
using Google.Protobuf;
using Moq;
using Sprechen.Service.Options;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

public sealed class SpeechGrpcServiceSynthesisTests
{
    [Fact]
    public async Task TextToSpeechToStream_MapsProtoMimeToCoreAndBack()
    {
        var language = new Mock<ISpeechService>();
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);
        var sample = new byte[] { 0x7, 0x8 };

        language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Wav,
                1.25f,
                It.IsAny<string?>(),
                It.IsAny<TextToSpeechPolitenessLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns(SingleChunk(sample, AudioMimeType.Wav));

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object);
        var writer = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream");
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioWav,
            SpeechRate = 1.25f
        };

        await service.TextToSpeechToStream(request, writer, context);

        var response = Assert.Single(writer.Items);
        Assert.Equal(SprechenProto.AudioMimeType.AudioWav, response.MimeType);
        Assert.Equal(ByteString.CopyFrom(sample), response.Data);
        language.VerifyAll();
    }

    [Fact]
    public async Task TextToSpeechToStream_WhenSpeechRateIsMissing_UsesDefaultRate()
    {
        var language = new Mock<ISpeechService>();
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);
        var sample = new byte[] { 0x2 };

        language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Pcm,
                1.0f,
                "de",
                TextToSpeechPolitenessLevel.Unspecified,
                It.IsAny<CancellationToken>()))
            .Returns(SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object);
        var writer = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        await service.TextToSpeechToStream(request, writer, GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream"));

        Assert.NotEmpty(writer.Items);
        language.VerifyAll();
    }

    [Fact]
    public async Task TextToSpeechToStream_MapsPolitenessLevelToCore()
    {
        var language = new Mock<ISpeechService>();
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);
        var sample = new byte[] { 0x1 };

        language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Pcm,
                It.IsAny<float>(),
                "de",
                TextToSpeechPolitenessLevel.Informal,
                It.IsAny<CancellationToken>()))
            .Returns(SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object);
        var writer = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream");
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm,
            PolitenessLevel = SprechenProto.TextToSpeechPolitenessLevel.TtsPolitenessInformal
        };

        await service.TextToSpeechToStream(request, writer, context);

        Assert.NotEmpty(writer.Items);
        language.VerifyAll();
    }

    [Fact]
    public async Task TextToSpeechToStream_Pcm_IsChunkedForLowLatency()
    {
        var language = new Mock<ISpeechService>();
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);
        var sample = new byte[5000];
        for (var i = 0; i < sample.Length; i++)
        {
            sample[i] = (byte)(i % 256);
        }

        language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Pcm,
                It.IsAny<float>(),
                It.IsAny<string?>(),
                It.IsAny<TextToSpeechPolitenessLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns(SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object);
        var writer = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream");
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        await service.TextToSpeechToStream(request, writer, context);

        Assert.Equal(2, writer.Items.Count);
        Assert.All(writer.Items, r => Assert.Equal(SprechenProto.AudioMimeType.AudioPcm, r.MimeType));
        Assert.All(writer.Items, r => Assert.Equal(24_000, r.SampleRateHz));
        Assert.Equal(4096, writer.Items[0].Data.Length);
        Assert.Equal(904, writer.Items[1].Data.Length);

        var combined = new byte[sample.Length];
        writer.Items[0].Data.Span.CopyTo(combined);
        writer.Items[1].Data.Span.CopyTo(combined.AsSpan(writer.Items[0].Data.Length));
        Assert.Equal(sample, combined);
        language.VerifyAll();
    }

    [Fact]
    public async Task TextToSpeechToStream_Pcm_WithAudioPacingEnabled_DelaysStreaming()
    {
        var language = new Mock<ISpeechService>();
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);
        var sample = new byte[8192];
        for (var i = 0; i < sample.Length; i++)
        {
            sample[i] = (byte)(i % 256);
        }

        language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Pcm,
                It.IsAny<float>(),
                It.IsAny<string?>(),
                It.IsAny<TextToSpeechPolitenessLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns(() => SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        var pacedService = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object,
            new AudioPacingOptions { Enabled = true });
        var pacedWriter = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var pacedContext = GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream");
        var pacedSw = Stopwatch.StartNew();
        await pacedService.TextToSpeechToStream(request, pacedWriter, pacedContext);
        pacedSw.Stop();

        var unpacedService = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object,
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

        language.Verify(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Pcm,
                It.IsAny<float>(),
                It.IsAny<string?>(),
                It.IsAny<TextToSpeechPolitenessLevel>(),
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task TextToSpeechToStream_ClientCancellation_DoesNotThrow()
    {
        var language = new Mock<ISpeechService>();
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);

        var sample = new byte[5000];
        for (var i = 0; i < sample.Length; i++)
        {
            sample[i] = (byte)(i % 256);
        }

        language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Pcm,
                It.IsAny<float>(),
                It.IsAny<string?>(),
                It.IsAny<TextToSpeechPolitenessLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns(SingleChunk(sample, AudioMimeType.Pcm, sampleRateHz: 24_000));

        using var cts = new CancellationTokenSource();
        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object);
        var writer = new CancellingServerStreamWriter<SprechenProto.AudioResponse>(cts, cancelAfterWrites: 1);
        var context = GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream", cts.Token);
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        await service.TextToSpeechToStream(request, writer, context);

        Assert.Single(writer.Items);
        Assert.Equal(SprechenProto.AudioMimeType.AudioPcm, writer.Items[0].MimeType);
        Assert.Equal(24_000, writer.Items[0].SampleRateHz);
        language.VerifyAll();
    }

    private static async IAsyncEnumerable<AudioSynthesisChunk> SingleChunk(byte[] data, AudioMimeType mime, int sampleRateHz)
    {
        await Task.Yield();
        yield return new AudioSynthesisChunk(data, mime, sampleRateHz);
    }

    private static IAsyncEnumerable<AudioSynthesisChunk> SingleChunk(byte[] data, AudioMimeType mime)
    {
        return SingleChunk(data, mime, sampleRateHz: 0);
    }
}
