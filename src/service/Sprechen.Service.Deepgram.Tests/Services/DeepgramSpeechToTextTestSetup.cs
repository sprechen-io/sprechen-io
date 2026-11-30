using global::Deepgram.Models.Listen.v2.WebSocket;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Language.Flow;
using Sprechen.Service.Deepgram.Services;
using Sprechen.Service.Deepgram.Tests.TestDoubles;
using static Sprechen.Service.Deepgram.Tests.Services.DeepgramSpeechToTextTestSetup;
using DeepgramListenRestClient = global::Deepgram.Clients.Interfaces.v1.IListenRESTClient;
using DeepgramListenWebSocketClient = global::Deepgram.Clients.Interfaces.v2.IListenWebSocketClient;
using Prerecorded = global::Deepgram.Models.Listen.v1.REST;

namespace Sprechen.Service.Deepgram.Tests.Services;

internal static class DeepgramSpeechToTextTestSetup
{
    public static DeepgramSpeechToTextAdapter CreateAdapter(
        DeepgramListenRestClient? restClient = null,
        IDeepgramListenWebSocketClientFactory? wsFactory = null,
        ILogger<DeepgramPrerecordedTranscriptionClient>? logger = null)
    {
        restClient ??= new Mock<DeepgramListenRestClient>(MockBehavior.Strict).Object;
        wsFactory ??= new DelegatingDeepgramListenWebSocketClientFactory(static () =>
            throw new InvalidOperationException("WebSocket client factory should not be used in this scenario."));
        var options = Microsoft.Extensions.Options.Options.Create(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            SttModel = "nova-3-general"
        });
        var prerecordedClient = new DeepgramPrerecordedTranscriptionClient(
            restClient,
            options,
            logger ?? NullLogger<DeepgramPrerecordedTranscriptionClient>.Instance);
        return new DeepgramSpeechToTextAdapter(
            wsFactory,
            prerecordedClient,
            options,
            NullLogger<DeepgramSpeechToTextAdapter>.Instance);
    }

    public static async IAsyncEnumerable<byte[]> SingleChunk(byte[] chunk)
    {
        await Task.Yield();
        yield return chunk;
    }

    public static byte[] PcmForDurationMs(int durationMs)
        => new byte[16_000 * 2 * durationMs / 1_000];

    public static DeepgramOptions CreateSchemaOptions(
        bool enableCommandKeyterms,
        bool enableWakeWordKeyterms,
        bool enableConfirmationKeyterms)
    {
        return new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            SttModel = "nova-3-general",
            EnableCommandKeyterms = enableCommandKeyterms,
            EnableWakeWordKeyterms = enableWakeWordKeyterms,
            EnableConfirmationKeyterms = enableConfirmationKeyterms
        };
    }

    public static string[] CreateExampleKeyterms()
        => ["Einfaches Beispiel", "Komplexes Beispiel"];

    public static CommandKeytermVocabulary CreateOverLimitCommandVocabulary()
    {
        return new CommandKeytermVocabulary(
            new Dictionary<string, IEnumerable<string>>(StringComparer.Ordinal)
            {
                ["de"] = Enumerable.Range(0, DeepgramKeytermRequestPolicy.MaximumCount + 1)
                    .Select(index => $"command-{index}")
            });
    }
}

internal sealed class PrerecordedTranscriptionTestSetup
{
    public PrerecordedTranscriptionTestSetup()
    {
        Adapter = DeepgramSpeechToTextTestSetup.CreateAdapter(RestClient.Object, logger: Logger);
    }

    public Mock<DeepgramListenRestClient> RestClient { get; } = new(MockBehavior.Strict);
    public RecordingLogger<DeepgramPrerecordedTranscriptionClient> Logger { get; } = new();
    public DeepgramSpeechToTextAdapter Adapter { get; }
    public byte[]? RequestPayload { get; private set; }
    public Prerecorded.PreRecordedSchema? RequestSchema { get; private set; }
    public Dictionary<string, string>? RequestAddons { get; private set; }

    public Task<SpeechTranscript> TranscribePcmAsync(
        int durationMs,
        string? languageCode,
        RecognitionProfile recognitionProfile = RecognitionProfile.Conversational,
        SpeechKeyterms? keyterms = null,
        string? clientCorrelationId = null)
    {
        return Adapter.TranscribeStreamingAsync(
            SingleChunk(PcmForDurationMs(durationMs)),
            AudioMimeType.Pcm,
            CancellationToken.None,
            languageCode,
            recognitionProfile,
            keyterms,
            clientCorrelationId);
    }

    public void RespondWithTranscript(string transcript, double confidence, string? requestId = null)
    {
        var results = new Prerecorded.Results
        {
            Channels =
            [
                new Prerecorded.Channel
                {
                    Alternatives =
                    [
                        new Prerecorded.Alternative { Transcript = transcript, Confidence = confidence }
                    ]
                }
            ]
        };

        RespondWith(requestId is null
            ? new Prerecorded.SyncResponse { Results = results }
            : new Prerecorded.SyncResponse
            {
                Results = results,
                Metadata = new Prerecorded.Metadata { RequestId = requestId }
            });
    }

    public void RespondWith(Prerecorded.SyncResponse response)
        => ExpectTranscribeFile().ReturnsAsync(response);

    public void FailWith(Exception exception)
        => ExpectTranscribeFile().ThrowsAsync(exception);

    private ISetup<DeepgramListenRestClient, Task<Prerecorded.SyncResponse>> ExpectTranscribeFile()
    {
        var request = RestClient.Setup(c => c.TranscribeFile(
            It.IsAny<byte[]>(),
            It.IsAny<Prerecorded.PreRecordedSchema>(),
            It.IsAny<CancellationTokenSource?>(),
            It.IsAny<Dictionary<string, string>?>(),
            It.IsAny<Dictionary<string, string>?>()));
        request.Callback((byte[] payload, Prerecorded.PreRecordedSchema schema, CancellationTokenSource? _,
            Dictionary<string, string>? addons, Dictionary<string, string>? _) =>
        {
            RequestPayload = payload;
            RequestSchema = schema;
            RequestAddons = addons;
        });
        return request;
    }
}

internal sealed class LiveTranscriptionTestSetup
{
    private EventHandler<ResultResponse>? _onResult;
    private EventHandler<CloseResponse>? _onClose;

    public LiveTranscriptionTestSetup(MockBehavior behavior = MockBehavior.Strict)
    {
        Client = new Mock<DeepgramListenWebSocketClient>(behavior);
        Factory = new DelegatingDeepgramListenWebSocketClientFactory(() => Client.Object);
        Adapter = DeepgramSpeechToTextTestSetup.CreateAdapter(wsFactory: Factory);
    }

    public Mock<DeepgramListenWebSocketClient> Client { get; }
    public DelegatingDeepgramListenWebSocketClientFactory Factory { get; }
    public DeepgramSpeechToTextAdapter Adapter { get; }

    public static LiveTranscriptionTestSetup CreateForTranscription(bool requireMipOptOut = false)
    {
        var setup = new LiveTranscriptionTestSetup();
        setup.AllowTranscription(requireMipOptOut);
        return setup;
    }

    public void ExpectInterimOnSend(string transcript, double confidence)
    {
        Client.Setup(c => c.Send(It.IsAny<byte[]>(), It.IsAny<int>()))
            .Callback(() => EmitResult(transcript, isFinal: false, confidence: confidence));
    }

    public void ExpectFinalResultOnFinalize(string transcript, double confidence)
    {
        Client.Setup(c => c.SendFinalize())
            .Callback(() =>
            {
                EmitResult(transcript, isFinal: true, confidence: confidence);
                Close();
            })
            .Returns(Task.CompletedTask);
    }

    public void AllowConnection(bool requireMipOptOut = false)
    {
        Client.Setup(c => c.Connect(
                It.IsAny<LiveSchema>(),
                It.IsAny<CancellationTokenSource>(),
                It.Is<Dictionary<string, string>>(addons =>
                    !requireMipOptOut || (addons.ContainsKey("mip_opt_out") && addons["mip_opt_out"] == "true")),
                It.IsAny<Dictionary<string, string>>()))
            .ReturnsAsync(true);
    }

    private void AllowTranscription(bool requireMipOptOut)
    {
        Client.Setup(c => c.Subscribe(It.IsAny<EventHandler<ResultResponse>>()))
            .Callback<EventHandler<ResultResponse>>(handler => _onResult = handler)
            .ReturnsAsync(true);
        Client.Setup(c => c.Subscribe(It.IsAny<EventHandler<ErrorResponse>>()))
            .ReturnsAsync(true);
        Client.Setup(c => c.Subscribe(It.IsAny<EventHandler<CloseResponse>>()))
            .Callback<EventHandler<CloseResponse>>(handler => _onClose = handler)
            .ReturnsAsync(true);
        AllowConnection(requireMipOptOut);
        Client.Setup(c => c.Stop(It.IsAny<CancellationTokenSource>(), It.IsAny<bool>()))
            .ReturnsAsync(true);
    }

    public void EmitResult(string transcript, bool isFinal, double confidence)
    {
        _onResult?.Invoke(null, new ResultResponse
        {
            Channel = new Channel
            {
                Alternatives = new[] { new Alternative { Transcript = transcript, Confidence = confidence } }
            },
            IsFinal = isFinal
        });
    }

    public void Close() => _onClose?.Invoke(null, new CloseResponse());
}
