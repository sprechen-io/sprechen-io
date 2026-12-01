using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Sprechen.Service.Tests.TestDoubles;
using Xunit;
using static Sprechen.Service.Tests.Grpc.Endpoints.GrpcRecognitionStreamTestData;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

public sealed class SpeechGrpcServiceTranscriptionTests
{
    private readonly Mock<ISpeechService> _language = new(MockBehavior.Strict);
    private readonly ISupportedLanguagesService _supportedLanguages =
        GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false).Object;

    [Fact]
    public async Task SpeechToText_WhenConfidencePresent_MapsConfidence()
    {
        SetupPcmTranscription(_language)
            .ReturnsAsync(new SpeechTranscript("hallo", 72));

        var response = await TranscribeAsync();

        Assert.Equal("hallo", response.Text);
        Assert.True(response.HasConfidence);
        Assert.Equal(72, response.Confidence);
        _language.VerifyAll();
    }

    [Fact]
    public async Task SpeechToText_WhenConfidenceMissing_LeavesConfidenceUnset()
    {
        SetupPcmTranscription(_language)
            .ReturnsAsync(new SpeechTranscript("hallo", null));

        var response = await TranscribeAsync();

        Assert.Equal("hallo", response.Text);
        Assert.False(response.HasConfidence);
        _language.VerifyAll();
    }

    [Fact]
    public async Task SpeechToTextStream_MapsConfidencePerItem()
    {
        SetupPcmConversation(_language)
            .Returns(StreamConversationResults(
                new SpeechConversationTranscriptUpdateEvent("eins", 61, null),
                new SpeechConversationTranscriptFinalizedEvent("zwei", null, null),
                new SpeechConversationTranscriptFinalizedEvent(" ", 99, null)));

        var writer = await StreamTranscriptsAsync();

        Assert.Equal(2, writer.Items.Count);
        Assert.Equal("eins", writer.Items[0].Text);
        Assert.True(writer.Items[0].HasConfidence);
        Assert.Equal(61, writer.Items[0].Confidence);
        Assert.Equal("zwei", writer.Items[1].Text);
        Assert.False(writer.Items[1].HasConfidence);
        _language.VerifyAll();
    }

    [Fact]
    public async Task SpeechToTextStream_IgnoresNonTranscriptConversationEvents()
    {
        SetupPcmConversation(_language)
            .Returns(StreamConversationResults(
                new SpeechConversationTurnStartedEvent(1),
                new SpeechConversationLanguageDetectedEvent(["de"], 1),
                new SpeechConversationTranscriptUpdateEvent("eins", 61, 1),
                new SpeechConversationEndOfTurnEvent(1, "eins"),
                new SpeechConversationCompletedEvent()));

        var writer = await StreamTranscriptsAsync();

        var transcript = Assert.Single(writer.Items);
        Assert.Equal("eins", transcript.Text);
        Assert.True(transcript.HasConfidence);
        Assert.Equal(61, transcript.Confidence);
        _language.VerifyAll();
    }

    [Fact]
    public async Task SpeechToText_DoesNotLogRecognizedTranscriptContent()
    {
        SetupPcmTranscription(_language)
            .ReturnsAsync(new SpeechTranscript("okay luma anwendungskatalog oeffnen", 88));
        var logger = new RecordingLogger<SpeechGrpcService>();

        var response = await TranscribeAsync(logger);

        Assert.Equal("okay luma anwendungskatalog oeffnen", response.Text);
        VerifyLogDoesNotContain(logger, "okay luma anwendungskatalog oeffnen");
        _language.VerifyAll();
    }

    private Task<SprechenProto.SpeechTranscript> TranscribeAsync(ILogger<SpeechGrpcService>? logger = null)
    {
        var service = SpeechGrpcServiceTestFactory.Create(
            _language.Object, _supportedLanguages, logger ?? NullLogger<SpeechGrpcService>.Instance);
        return service.SpeechToText(
            CreatePcmRequestStream(), GrpcEndpointTestFactory.CreateContext("SpeechToText"));
    }

    private async Task<RecordingServerStreamWriter<SprechenProto.SpeechTranscript>> StreamTranscriptsAsync()
    {
        var service = SpeechGrpcServiceTestFactory.Create(_language.Object, _supportedLanguages);
        var writer = new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>();
        await service.SpeechToTextStream(
            CreatePcmRequestStream(), writer, GrpcEndpointTestFactory.CreateContext("SpeechToTextStream"));
        return writer;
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
