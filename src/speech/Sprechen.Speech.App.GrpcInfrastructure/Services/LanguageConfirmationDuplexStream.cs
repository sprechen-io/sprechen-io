using Grpc.Core;
using Sprechen.Proto;
using Sprechen.Speech.App.Contracts.Services;
using GrpcSpeechConversationEvent = Sprechen.Proto.SpeechConversationEventMessage;

namespace Sprechen.Speech.App.GrpcInfrastructure.Services;

/// <summary>
/// Besitzt Audioquelle, gRPC-Aufruf und Schleifen bis zum Abschluss der Freigabe.
/// </summary>
internal sealed class LanguageConfirmationDuplexStream
{
    private readonly ISpeechAudioChunkSource _audioSource;
    private readonly AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> _speechCall;
    private readonly GrpcDuplexStreamTeardown _teardown;
    private readonly CancellationTokenSource _sessionCts;
    private readonly Task _sendTask;
    private readonly Task _receiveTask;

    public LanguageConfirmationDuplexStream(
        ISpeechAudioChunkSource audioSource,
        AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> speechCall,
        string? languageCode,
        LanguageConfirmationConversationState conversationState,
        GrpcDuplexStreamTeardown teardown,
        CancellationToken cancellationToken)
    {
        _audioSource = audioSource;
        _speechCall = speechCall;
        _teardown = teardown;
        _sessionCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        _sendTask = new GrpcAudioChunkSendLoop().WriteAsync(
            audioSource.Chunks,
            speechCall.RequestStream,
            new GrpcAudioChunkSendLoop.RequestOptions(audioSource.MimeType, languageCode),
            _sessionCts.Token);
        _receiveTask = new LanguageConfirmationStreamingReceiveLoop(conversationState, _sessionCts.Token)
            .RunAsync(speechCall.ResponseStream, _sessionCts.Token);
    }

    public async Task StopAsync()
    {
        try
        {
            await _audioSource.StopAsync(CancellationToken.None).ConfigureAwait(false);
            await _teardown.AwaitSendReceiveWithGraceAsync(_sendTask, _receiveTask, _sessionCts).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw SpeechErrorExceptionFactory.Create(ex, _sessionCts.Token);
        }
    }

    public async Task DisposeAsync(Task? stopTask)
    {
        if (stopTask is null)
        {
            _sessionCts.Cancel();
        }
        else
        {
            await _teardown.AwaitInFlightStopWithGraceAsync(stopTask, _sessionCts).ConfigureAwait(false);
        }

        try
        {
            await _audioSource.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Ein Fehler beim Freigeben der Audioquelle verhindert die weiteren Aufräumschritte nicht.
        }

        _speechCall.Dispose();

        // Auch beim direkten Freigeben ohne Stopp die Fehler beider Schleifen beobachten.
        await GrpcDuplexStreamTeardown.ObserveAsync(_sendTask).ConfigureAwait(false);
        await GrpcDuplexStreamTeardown.ObserveAsync(_receiveTask).ConfigureAwait(false);
        _sessionCts.Dispose();
    }
}
