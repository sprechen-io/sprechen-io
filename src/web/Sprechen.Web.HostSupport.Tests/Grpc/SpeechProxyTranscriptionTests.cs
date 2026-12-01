using Sprechen.Tests.TestDoubles;
using Sprechen.Web.HostSupport.Grpc.Adapter;
using Sprechen.Web.HostSupport.Tests.TestDoubles;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Grpc.SpeechProxyTestCall;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Web.HostSupport.Tests.Grpc;

[Collection(nameof(SpeechProxyServiceTests))]
public sealed class SpeechProxyTranscriptionTests
{
    [Fact]
    public async Task SpeechToText_BackendReturnsNoTranscript_ReturnsEmptyTranscript()
    {
        var requestWriter = new CollectingClientStreamWriter<SprechenProto.AudioChunk>();
        var backend = new FakeLanguageClient(
            textToSpeechToStream: null,
            speechToText: _ => CreateRecognitionCall(requestWriter, Task.FromResult(new SprechenProto.SpeechTranscript())));

        var logger = new RecordingLogger<SpeechProxyService>();
        var proxy = new SpeechProxyService(backend, logger);
        var requestStream = CreateAudioRequestStream();

        var response = await proxy.SpeechToText(requestStream, CreateContext("SpeechToText"));

        Assert.Equal(string.Empty, response.Text);
        Assert.False(response.HasConfidence);
    }

    [Fact]
    public async Task SpeechToTextStream_BackendReturnsNoTranscript_ForwardsEmptyTranscript()
    {
        var requestWriter = new CollectingClientStreamWriter<SprechenProto.AudioChunk>();
        var backend = new FakeLanguageClient(
            textToSpeechToStream: null,
            speechToTextStream: _ => CreateDuplexCall(
                requestWriter,
                SequenceAsyncStreamReader<SprechenProto.SpeechTranscript>.IgnoringCancellation(
                    [new SprechenProto.SpeechTranscript()])));

        var logger = new RecordingLogger<SpeechProxyService>();
        var proxy = new SpeechProxyService(backend, logger);
        var requestStream = CreateAudioRequestStream();
        var responseWriter = new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>();

        await proxy.SpeechToTextStream(requestStream, responseWriter, CreateContext("SpeechToTextStream"));

        var response = Assert.Single(responseWriter.Items);
        Assert.Equal(string.Empty, response.Text);
        Assert.False(response.HasConfidence);
    }
}
