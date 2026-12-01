using Sprechen.Proto;
using Sprechen.Tests.TestDoubles;
using Sprechen.Web.HostSupport.Grpc.Adapter;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Grpc.SpeechProxyTestCall;

namespace Sprechen.Web.HostSupport.Tests.Grpc;

public sealed class SpeechProxyClientStreamForwarderTests
{
    [Fact]
    public async Task ForwardAsync_ForwardsAllRequestsCompletesStreamAndReturnsBackendResponse()
    {
        var backendWriter = new CollectingClientStreamWriter<AudioChunk>();
        var backendResponse = new SpeechTranscript { Text = "hello" };
        using var call = CreateRecognitionCall(backendWriter, Task.FromResult(backendResponse));
        var requestStream = SequenceAsyncStreamReader<AudioChunk>.IgnoringCancellation(
        [
            new AudioChunk { LanguageCode = "de-DE" },
            new AudioChunk { LanguageCode = "en-US" }
        ]);

        var response = await new SpeechProxyClientStreamForwarder().ForwardAsync(
            call,
            requestStream,
            CancellationToken.None);

        Assert.Same(backendResponse, response);
        Assert.True(backendWriter.Completed);
        Assert.Equal(["de-DE", "en-US"], backendWriter.Messages.Select(message => message.LanguageCode));
    }
}
