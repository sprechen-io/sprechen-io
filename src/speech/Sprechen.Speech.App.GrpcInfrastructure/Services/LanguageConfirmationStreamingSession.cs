using Grpc.Core;
using Sprechen.Proto;
using Sprechen.Speech.App.Contracts.Services;
using GrpcSpeechConversationEvent = Sprechen.Proto.SpeechConversationEventMessage;

namespace Sprechen.Speech.App.GrpcInfrastructure.Services;

/// <summary>
/// Steuert den einmaligen Stopp und die Freigabe der Sprachbestätigung.
/// Ein Ergebnis ist nach erfolgreichem Stopp verfügbar.
/// </summary>
internal sealed class LanguageConfirmationStreamingSession : ILanguageConfirmationStreamingSession
{
    private static readonly TimeSpan DefaultStopGrace = TimeSpan.FromSeconds(2);

    private readonly object _gate = new();
    private readonly LanguageConfirmationConversationState _conversationState;
    private LanguageConfirmationDuplexStream? _stream;
    private Task<LanguageConfirmationStreamingResult>? _stopTask;
    private Task? _disposeTask;

    public LanguageConfirmationStreamingSession(
        ISpeechAudioChunkSource audioSource,
        AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> speechCall,
        string? languageCode,
        SupportedLanguages supportedLanguages,
        CancellationToken cancellationToken)
        : this(audioSource, speechCall, languageCode, supportedLanguages, DefaultStopGrace, cancellationToken)
    {
    }

    public LanguageConfirmationStreamingSession(
        ISpeechAudioChunkSource audioSource,
        AsyncDuplexStreamingCall<AudioChunk, GrpcSpeechConversationEvent> speechCall,
        string? languageCode,
        SupportedLanguages supportedLanguages,
        TimeSpan stopGrace,
        CancellationToken cancellationToken)
    {
        var teardown = new GrpcDuplexStreamTeardown(stopGrace);
        ArgumentNullException.ThrowIfNull(audioSource);
        ArgumentNullException.ThrowIfNull(speechCall);

        _conversationState = new LanguageConfirmationConversationState(supportedLanguages, languageCode);
        _stream = new LanguageConfirmationDuplexStream(
            audioSource, speechCall, languageCode, _conversationState, teardown, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Task stopTask;
        lock (_gate)
        {
            var stream = _stream ?? throw new ObjectDisposedException(nameof(LanguageConfirmationStreamingSession));
            stopTask = _stopTask ?? StartStop(stream);
        }

        return stopTask.WaitAsync(cancellationToken);
    }

    public Task<LanguageConfirmationStreamingResult> GetResultAsync(CancellationToken cancellationToken)
    {
        Task<LanguageConfirmationStreamingResult> resultTask;
        lock (_gate)
        {
            if (_stream is null)
            {
                throw new ObjectDisposedException(nameof(LanguageConfirmationStreamingSession));
            }

            if (_stopTask is not { IsCompletedSuccessfully: true })
            {
                throw new InvalidOperationException("StopAsync must be called before GetResultAsync.");
            }

            resultTask = _stopTask;
        }

        return resultTask.WaitAsync(cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (_disposeTask is not null)
            {
                return new ValueTask(_disposeTask);
            }

            var stream = _stream!;
            var stopTask = _stopTask;
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _disposeTask = completion.Task;
            _stream = null;
            _stopTask = null;
            _ = CompleteDisposalAsync(stream, stopTask, completion);
            return new ValueTask(completion.Task);
        }
    }

    private Task<LanguageConfirmationStreamingResult> StartStop(LanguageConfirmationDuplexStream stream)
    {
        var completion = new TaskCompletionSource<LanguageConfirmationStreamingResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        _stopTask = completion.Task;
        _ = CompleteStopAsync(stream, completion);
        return completion.Task;
    }

    private async Task CompleteStopAsync(
        LanguageConfirmationDuplexStream stream,
        TaskCompletionSource<LanguageConfirmationStreamingResult> completion)
    {
        var stopTask = StopCoreAsync(stream);
        await ((Task)stopTask).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        completion.SetFromTask(stopTask);
    }

    private async Task<LanguageConfirmationStreamingResult> StopCoreAsync(LanguageConfirmationDuplexStream stream)
    {
        await stream.StopAsync().ConfigureAwait(false);
        _conversationState.EnsureTranscriptPresent();
        return _conversationState.BuildResult();
    }

    private static async Task CompleteDisposalAsync(
        LanguageConfirmationDuplexStream stream,
        Task? stopTask,
        TaskCompletionSource completion)
    {
        var disposal = stream.DisposeAsync(stopTask);
        await disposal.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        completion.SetFromTask(disposal);
    }
}
