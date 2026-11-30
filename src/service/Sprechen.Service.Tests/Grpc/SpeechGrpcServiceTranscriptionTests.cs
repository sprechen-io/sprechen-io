using Moq;
using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Sprechen.Service.Tests.TestDoubles;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

public sealed class SpeechGrpcServiceTranscriptionTests
{
    [Fact]
    public async Task SpeechToText_WhenConfidencePresent_MapsConfidence()
    {
        var language = new Mock<ISpeechService>(MockBehavior.Strict);
        language.Setup(s => s.TranscribeStreamingAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de",
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<string?>()))
            .ReturnsAsync(new SpeechTranscript("hallo", 72));
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object);

        var response = await service.SpeechToText(
            CreateSpeechToTextRequestStream(),
            GrpcEndpointTestFactory.CreateContext("SpeechToText"));

        Assert.Equal("hallo", response.Text);
        Assert.True(response.HasConfidence);
        Assert.Equal(72, response.Confidence);
        language.VerifyAll();
    }

    [Fact]
    public async Task SpeechToText_WhenConfidenceMissing_LeavesConfidenceUnset()
    {
        var language = new Mock<ISpeechService>(MockBehavior.Strict);
        language.Setup(s => s.TranscribeStreamingAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de",
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<string?>()))
            .ReturnsAsync(new SpeechTranscript("hallo", null));
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object);

        var response = await service.SpeechToText(
            CreateSpeechToTextRequestStream(),
            GrpcEndpointTestFactory.CreateContext("SpeechToText"));

        Assert.Equal("hallo", response.Text);
        Assert.False(response.HasConfidence);
        language.VerifyAll();
    }

    [Fact]
    public async Task SpeechToTextStream_MapsConfidencePerItem()
    {
        var language = new Mock<ISpeechService>(MockBehavior.Strict);
        language.Setup(s => s.StreamConversationAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de"))
            .Returns(StreamConversationResults(
                new SpeechConversationTranscriptUpdateEvent("eins", 61, null),
                new SpeechConversationTranscriptFinalizedEvent("zwei", null, null),
                new SpeechConversationTranscriptFinalizedEvent(" ", 99, null)));
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object);
        var writer = new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>();

        await service.SpeechToTextStream(
            CreateSpeechToTextRequestStream(),
            writer,
            GrpcEndpointTestFactory.CreateContext("SpeechToTextStream"));

        Assert.Equal(2, writer.Items.Count);
        Assert.Equal("eins", writer.Items[0].Text);
        Assert.True(writer.Items[0].HasConfidence);
        Assert.Equal(61, writer.Items[0].Confidence);
        Assert.Equal("zwei", writer.Items[1].Text);
        Assert.False(writer.Items[1].HasConfidence);
        language.VerifyAll();
    }

    [Fact]
    public async Task SpeechToTextStream_IgnoresNonTranscriptConversationEvents()
    {
        var language = new Mock<ISpeechService>(MockBehavior.Strict);
        language.Setup(s => s.StreamConversationAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de"))
            .Returns(StreamConversationResults(
                new SpeechConversationTurnStartedEvent(1),
                new SpeechConversationLanguageDetectedEvent(["de"], 1),
                new SpeechConversationTranscriptUpdateEvent("eins", 61, 1),
                new SpeechConversationEndOfTurnEvent(1, "eins"),
                new SpeechConversationCompletedEvent()));
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object);
        var writer = new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>();

        await service.SpeechToTextStream(
            CreateSpeechToTextRequestStream(),
            writer,
            GrpcEndpointTestFactory.CreateContext("SpeechToTextStream"));

        var transcript = Assert.Single(writer.Items);
        Assert.Equal("eins", transcript.Text);
        Assert.True(transcript.HasConfidence);
        Assert.Equal(61, transcript.Confidence);
        language.VerifyAll();
    }

    [Fact]
    public async Task SpeechToText_DoesNotLogRecognizedTranscriptContent()
    {
        var language = new Mock<ISpeechService>(MockBehavior.Strict);
        language.Setup(s => s.TranscribeStreamingAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de",
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<string?>()))
            .ReturnsAsync(new SpeechTranscript("okay luma anwendungskatalog oeffnen", 88));
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);
        var logger = new RecordingLogger<SpeechGrpcService>();

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object,
            logger);

        var response = await service.SpeechToText(
            CreateSpeechToTextRequestStream(),
            GrpcEndpointTestFactory.CreateContext("SpeechToText"));

        Assert.Equal("okay luma anwendungskatalog oeffnen", response.Text);
        VerifyLogDoesNotContain(logger, "okay luma anwendungskatalog oeffnen");
        language.VerifyAll();
    }

    private static SequenceAsyncStreamReader<SprechenProto.AudioChunk> CreateSpeechToTextRequestStream()
        => GrpcRecognitionEndpointTestFactory.CreatePcmRequestStream();

    private static async IAsyncEnumerable<SpeechConversationEvent> StreamConversationResults(params SpeechConversationEvent[] results)
    {
        foreach (var result in results)
        {
            await Task.Yield();
            yield return result;
        }
    }

    private static void VerifyLogDoesNotContain(
        RecordingLogger<SpeechGrpcService> logger,
        string forbiddenFragment)
    {
        Assert.DoesNotContain(
            logger.Entries,
            entry => ContainsFragment(entry.Message, forbiddenFragment));
    }

    private static bool ContainsFragment(string message, string fragment)
    {
        return message.Contains(fragment, StringComparison.Ordinal);
    }
}
