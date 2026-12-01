using Grpc.Core;
using Sprechen.Proto;
using Sprechen.Speech.App.Contracts.Services;
using GrpcSpeechConversationEvent = Sprechen.Proto.SpeechConversationEventMessage;

namespace Sprechen.Speech.App.GrpcInfrastructure.Services;

/// <summary>
/// Verbindet lokale Audioaufnahme, gRPC-Schleifen und Ereigniskanal und teilt laufende Abschlussaufgaben,
/// damit parallele Aufrufer denselben Stopp oder dieselbe Freigabe abwarten.
/// </summary>
internal sealed class SpeechToTextStreamingSession : ISpeechToTextStreamingSession
{
    private static readonly TimeSpan DefaultStopGrace = TimeSpan.FromSeconds(2);

    private readonly object _gate = new();
    private readonly SpeechToTextStreamingSessionTrace _trace;
    private readonly SpeechToTextStreamingResources _resources;

    private Task? _stopTask;
    private Task? _disposeTask;

    public SpeechToTextStreamingSession(
        ISpeechAudioChunkSource audioSource,
        AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> call,
        RequestMetadata request,
        ISpeechClientTrace trace,
        CancellationToken cancellationToken)
        : this(audioSource, call, request, trace, DefaultStopGrace, cancellationToken)
    {
    }

    public SpeechToTextStreamingSession(
        ISpeechAudioChunkSource audioSource,
        AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> call,
        RequestMetadata request,
        ISpeechClientTrace trace,
        TimeSpan stopGrace,
        CancellationToken cancellationToken)
    {
        var teardown = new GrpcDuplexStreamTeardown(stopGrace);

        var languageCode = request.LanguageCode;
        var normalizedLanguageCode = string.IsNullOrWhiteSpace(languageCode) ? null : languageCode.Trim();

        ArgumentNullException.ThrowIfNull(audioSource);
        ArgumentNullException.ThrowIfNull(call);
        _trace = new SpeechToTextStreamingSessionTrace(trace, request.CorrelationId, normalizedLanguageCode);
        _resources = new SpeechToTextStreamingResources(
            audioSource, call, teardown, _trace, normalizedLanguageCode, cancellationToken);

        _ = _trace.StartedAsync();
    }

    public IAsyncEnumerable<SpeechConversationEvent> Events => _resources.Events;

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Task stopTask;
        lock (_gate)
        {
            stopTask = _stopTask ??= StopCoreAsync();
        }

        await stopTask.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        Task? stopTask;
        lock (_gate)
        {
            stopTask = _stopTask;
        }

        if (stopTask is not null)
        {
            await _resources.AwaitInFlightStopWithGraceAsync(stopTask).ConfigureAwait(false);
            return;
        }

        _resources.Cancel();
        await DisposeOnceAsync().ConfigureAwait(false);
    }

    private async Task StopCoreAsync()
    {
        try
        {
            await _trace.StoppingAsync().ConfigureAwait(false);

            await _resources.StopAudioAsync().ConfigureAwait(false);
            await _resources.AwaitLoopsWithGraceAsync().ConfigureAwait(false);

            await _trace.StopCompletedAsync().ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            await _trace.StopFailedAsync(ex.StatusCode).ConfigureAwait(false);
            throw SpeechErrorExceptionFactory.Create(ex, _resources.SessionToken);
        }
        finally
        {
            await DisposeOnceAsync().ConfigureAwait(false);
        }
    }

    private Task DisposeOnceAsync()
    {
        lock (_gate)
        {
            _disposeTask ??= DisposeCoreAsync();
            return _disposeTask;
        }
    }

    private async Task DisposeCoreAsync()
    {
        await _resources.DisposeAsync().ConfigureAwait(false);
        _stopTask = null;

        await _trace.DisposedAsync().ConfigureAwait(false);
    }

    internal readonly record struct RequestMetadata(string? LanguageCode, string CorrelationId);
}
