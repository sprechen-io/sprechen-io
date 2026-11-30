using Grpc.Core;
using Sprechen.Proto;
using Sprechen.Speech.App.Contracts.Services;
using GrpcSpeechConversationEvent = Sprechen.Proto.SpeechConversationEventMessage;

namespace Sprechen.Speech.App.GrpcInfrastructure.Services;

/// <summary>
/// Hält Audioquelle, Duplexaufruf und die laufenden Schleifen bis zur gemeinsamen Freigabe.
/// </summary>
internal sealed class SpeechToTextStreamingResources
{
    private readonly CancellationTokenSource _sessionCts;
    private readonly SpeechToTextStreamingEventChannel _events;
    private readonly GrpcDuplexStreamTeardown _teardown;

    private ISpeechAudioChunkSource? _audioSource;
    private AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent>? _call;
    private Task? _sendTask;
    private Task? _receiveTask;

    internal SpeechToTextStreamingResources(
        ISpeechAudioChunkSource audioSource,
        AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> call,
        GrpcDuplexStreamTeardown teardown,
        SpeechToTextStreamingSessionTrace trace,
        string? languageCode,
        CancellationToken cancellationToken)
    {
        _audioSource = audioSource;
        _call = call;
        _teardown = teardown;
        _sessionCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _events = new SpeechToTextStreamingEventChannel();

        _sendTask = new GrpcAudioChunkSendLoop().WriteAsync(
            audioSource.Chunks,
            call.RequestStream,
            new GrpcAudioChunkSendLoop.RequestOptions(audioSource.MimeType, languageCode),
            _sessionCts.Token);

        var receiveLoop = new SpeechToTextStreamingReceiveLoop(_events, trace, _sessionCts.Token);
        _receiveTask = receiveLoop.RunAsync(call.ResponseStream, _sessionCts.Token);
    }

    internal IAsyncEnumerable<SpeechConversationEvent> Events => _events.Events;

    internal CancellationToken SessionToken => _sessionCts.Token;

    internal Task StopAudioAsync() =>
        _audioSource is not null ? _audioSource.StopAsync(CancellationToken.None) : Task.CompletedTask;

    internal Task AwaitLoopsWithGraceAsync() =>
        _teardown.AwaitSendReceiveWithGraceAsync(_sendTask, _receiveTask, _sessionCts);

    internal Task AwaitInFlightStopWithGraceAsync(Task stopTask) =>
        _teardown.AwaitInFlightStopWithGraceAsync(stopTask, _sessionCts);

    internal void Cancel() => GrpcDuplexStreamTeardown.Cancel(_sessionCts);

    internal async Task DisposeAsync()
    {
        if (_audioSource is not null)
        {
            try
            {
                await _audioSource.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
                // Ein Fehler beim Freigeben der Audioquelle verhindert die weiteren Aufräumschritte nicht.
            }
            _audioSource = null;
        }

        _call?.Dispose();
        _call = null;

        _events.Complete();

        // Auch beim direkten Freigeben ohne vorherigen Stopp müssen beide Schleifen
        // beobachtet werden, bevor die Abbruchquelle freigegeben wird.
        await GrpcDuplexStreamTeardown.ObserveAsync(_sendTask).ConfigureAwait(false);
        await GrpcDuplexStreamTeardown.ObserveAsync(_receiveTask).ConfigureAwait(false);

        _sessionCts.Dispose();
        _sendTask = null;
        _receiveTask = null;
    }
}
